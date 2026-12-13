// ai-platform/1 smoke client (Go). Standard library only, so every step is visible.
//
//	go run . http://localhost:7701 [username]
//
// The same steps as the .NET and TypeScript clients:
// discovery (§6) → sign in with the device flow (§7) → project, app, dev stage, developer key (§8)
// → GET models (§9.3) → one chat call per granted model on the OpenAI path → one call on the
// Anthropic path → the response headers of §9.6 on every call → a pass/fail table.
//
// Signing in: against the Agentics emulator the client approves its own device code through the
// emulator's demo extension (/x/agentics/demo/device/approve), which a real platform does not have;
// anywhere else it prints the code and waits for a person.
package main

import (
	"bytes"
	"encoding/json"
	"errors"
	"fmt"
	"io"
	"net/http"
	"net/url"
	"os"
	"sort"
	"strings"
	"time"
)

type obj = map[string]any

type result struct {
	status  int
	body    string
	json    obj
	headers http.Header
}

type row struct {
	step, detail string
	ok           bool
}

var (
	rows   []row
	client = &http.Client{Timeout: 60 * time.Second}
)

func add(step string, ok bool, detail string) {
	rows = append(rows, row{step, detail, ok})
	fmt.Fprintf(os.Stderr, "%s  %s  %s\n", mark(ok), step, detail)
}

func mark(ok bool) string {
	if ok {
		return "pass"
	}
	return "FAIL"
}

// Room for a reasoning model to think and still answer; at 40 it spent everything thinking and returned no text.
const maxTokens = 1024

// empty explains a 200 without text: the usual cause is a reasoning model that spent the whole budget thinking.
func empty(reason string) string {
	if reason == "" {
		reason = "?"
	}
	return fmt.Sprintf("200 but no text (stop: %s) — a reasoning model may have spent all %d max_tokens on thinking", reason, maxTokens)
}

func short(s string) string {
	s = strings.Join(strings.Fields(s), " ")
	if r := []rune(s); len(r) > 70 {
		return string(r[:70]) + "…"
	}
	return s
}

// at walks a decoded JSON value: at(v, "a", "b", 0, "c").
func at(v any, path ...any) any {
	for _, p := range path {
		switch k := p.(type) {
		case string:
			m, ok := v.(obj)
			if !ok {
				return nil
			}
			v = m[k]
		case int:
			a, ok := v.([]any)
			if !ok || k >= len(a) {
				return nil
			}
			v = a[k]
		}
	}
	return v
}

func str(v any, path ...any) string { s, _ := at(v, path...).(string); return s }

func send(method, u, bearer string, body any, extra map[string]string) (result, error) {
	var reader io.Reader
	if body != nil {
		b, _ := json.Marshal(body)
		reader = bytes.NewReader(b)
	}
	req, err := http.NewRequest(method, u, reader)
	if err != nil {
		return result{}, err
	}
	if bearer != "" {
		req.Header.Set("Authorization", "Bearer "+bearer)
	}
	if body != nil {
		req.Header.Set("Content-Type", "application/json")
	}
	for k, v := range extra {
		req.Header.Set(k, v)
	}
	return do(req)
}

func do(req *http.Request) (result, error) {
	resp, err := client.Do(req)
	if err != nil {
		return result{}, err
	}
	defer resp.Body.Close()
	b, _ := io.ReadAll(resp.Body)
	r := result{status: resp.StatusCode, body: string(b), headers: resp.Header}
	_ = json.Unmarshal(b, &r.json)
	return r, nil
}

func get(u, bearer string) (obj, error) {
	r, err := send("GET", u, bearer, nil, nil)
	if err != nil {
		return nil, err
	}
	if r.status != 200 {
		return nil, fmt.Errorf("GET %s: %d %s", u, r.status, short(r.body))
	}
	return r.json, nil
}

func postForm(u string, form url.Values) (result, error) {
	req, _ := http.NewRequest("POST", u, strings.NewReader(form.Encode()))
	req.Header.Set("Content-Type", "application/x-www-form-urlencoded")
	return do(req)
}

func run(baseURL, wantedUser string) error {
	// ---- L0 discovery (§6) ----
	discovery, err := get(baseURL+"/.well-known/ai-platform", "")
	if err != nil {
		return err
	}
	add("discovery", str(discovery, "contract") == "ai-platform/1",
		fmt.Sprintf("contract %s, platform %q", str(discovery, "contract"), str(discovery, "platform", "name")))
	auth := at(discovery, "auth")
	api := str(discovery, "controlPlane", "url")
	openai := str(discovery, "inference", "openai", "baseUrl")
	anthropic := str(discovery, "inference", "anthropic", "baseUrl")
	geographyHeader := str(discovery, "dataBoundary", "servedGeographyHeader")
	if geographyHeader == "" {
		geographyHeader = "ai-platform-geography"
	}
	prefix := str(discovery, "callerContext", "headerPrefix")
	if prefix == "" {
		prefix = "ai-platform-"
	}

	// ---- L1 sign-in: device flow (§7, RFC 8628) ----
	var deviceEndpoint, tokenEndpoint string
	if brokered, _ := at(auth, "brokered").(bool); brokered {
		deviceEndpoint, tokenEndpoint = str(auth, "deviceAuthorizationEndpoint"), str(auth, "tokenEndpoint")
	} else {
		oidc, err := get(str(auth, "issuer")+"/.well-known/openid-configuration", "")
		if err != nil {
			return err
		}
		deviceEndpoint, tokenEndpoint = str(oidc, "device_authorization_endpoint"), str(oidc, "token_endpoint")
	}
	clientID, resource := str(auth, "clientId"), str(auth, "resource")
	form := url.Values{"client_id": {clientID}, "scope": {str(auth, "scopes", "develop")}}
	if resource != "" {
		form.Set("resource", resource)
	}
	device, err := postForm(deviceEndpoint, form)
	if err != nil {
		return err
	}
	if device.status != 200 {
		return fmt.Errorf("device authorization: %d %s", device.status, short(device.body))
	}
	demo, _ := at(discovery, "extensions", "agentics", "demo").(bool)
	if demo {
		who := wantedUser
		if who == "" {
			users, err := get(baseURL+"/x/agentics/demo/users", "")
			if err != nil {
				return err
			}
			who = str(users, "users", 0, "username")
		}
		r, err := send("POST", baseURL+"/x/agentics/demo/device/approve", "", obj{"userCode": str(device.json, "user_code"), "username": who}, nil)
		if err != nil {
			return err
		}
		if r.status >= 300 {
			return fmt.Errorf("demo approval: %d %s", r.status, r.body)
		}
	} else {
		fmt.Fprintf(os.Stderr, "Open %s and enter %s\n", str(device.json, "verification_uri"), str(device.json, "user_code"))
	}
	interval := 5 * time.Second
	if n, ok := at(device.json, "interval").(float64); ok {
		interval = time.Duration(n) * time.Second
	}
	if demo {
		interval = 200 * time.Millisecond
	}
	token := ""
	for i := 0; token == "" && i < 120; i++ {
		tf := url.Values{
			"grant_type":  {"urn:ietf:params:oauth:grant-type:device_code"},
			"device_code": {str(device.json, "device_code")},
			"client_id":   {clientID},
		}
		if resource != "" {
			tf.Set("resource", resource)
		}
		r, err := postForm(tokenEndpoint, tf)
		if err != nil {
			return err
		}
		switch {
		case r.status == 200:
			token = str(r.json, "access_token")
		case str(r.json, "error") == "authorization_pending" || str(r.json, "error") == "slow_down":
			time.Sleep(interval)
		default:
			return fmt.Errorf("token: %s", r.body)
		}
	}
	if token == "" {
		return errors.New("the device code was not approved in time")
	}
	me, err := get(api+"/me", token)
	if err != nil {
		return err
	}
	note := ""
	if demo {
		note = " (approved through the emulator's demo extension)"
	}
	add("sign-in (device flow)", true, str(me, "username")+note)

	// ---- L2: catalogue, project, app, dev stage, developer key (§8) ----
	catalogue, err := get(api+"/models", token)
	if err != nil {
		return err
	}
	models, _ := at(catalogue, "models").([]any)
	var described []string
	roles := []any{}
	for _, m := range models {
		var geo []string
		for _, g := range at(m, "geography").([]any) {
			geo = append(geo, g.(string))
		}
		described = append(described, fmt.Sprintf("%s [%s]", str(m, "id"), strings.Join(geo, ",")))
		roles = append(roles, obj{"name": str(m, "id")})
	}
	add("catalogue (GET /api/v1/models)", len(models) > 0, strings.Join(described, ", "))

	const project, app, stage = "smoke", "smoke-client", "dev"
	r, err := send("POST", api+"/projects", token, obj{"id": project, "displayName": "Smoke test"}, nil)
	if err != nil {
		return err
	}
	if r.status != 201 && r.status != 409 {
		return fmt.Errorf("create project: %d %s", r.status, r.body)
	}
	r, err = send("PUT", fmt.Sprintf("%s/projects/%s/apps/%s", api, project, app), token, obj{"displayName": "Smoke client"}, nil)
	if err != nil {
		return err
	}
	if r.status != 200 && r.status != 201 {
		return fmt.Errorf("put app: %d %s", r.status, r.body)
	}
	// One role per catalogue model, so the grant (and GET models) shows every upstream, plus the well-known "chat"
	// (once: a catalogue may have a model called "chat" itself, and a role listed twice is refused).
	hasChat := false
	for _, m := range models {
		hasChat = hasChat || str(m, "id") == "chat"
	}
	if !hasChat {
		roles = append(roles, obj{"name": "chat"})
	}
	grant, err := send("PUT", fmt.Sprintf("%s/projects/%s/apps/%s/stages/%s", api, project, app, stage), token, obj{"roles": roles}, nil)
	if err != nil {
		return err
	}
	var reasons []string
	if rs, ok := at(grant.json, "reasons").([]any); ok {
		for _, x := range rs {
			reasons = append(reasons, str(x, "message"))
		}
	}
	detail := "status " + str(grant.json, "status")
	if len(reasons) > 0 {
		detail += "; " + strings.Join(reasons, "; ")
	}
	add("grant (PUT …/stages/dev)", str(grant.json, "status") == "active", detail)
	type grantedRole struct {
		role      string
		protocols []string
	}
	var granted []grantedRole
	if g, ok := at(grant.json, "roles").(obj); ok {
		for name, v := range g {
			var ps []string
			for _, p := range at(v, "protocols").([]any) {
				ps = append(ps, p.(string))
			}
			granted = append(granted, grantedRole{name, ps})
		}
	}
	sort.Slice(granted, func(i, j int) bool { return granted[i].role < granted[j].role })
	// AIP_MODELS=chat-fast,chat: call only these granted roles (the grant still asks for every model). Unset: call them all.
	var onlyModels []string
	for _, s := range strings.Split(os.Getenv("AIP_MODELS"), ",") {
		if s = strings.TrimSpace(s); s != "" {
			onlyModels = append(onlyModels, s)
		}
	}
	called := func(role string) bool {
		if len(onlyModels) == 0 {
			return true
		}
		for _, m := range onlyModels {
			if m == role {
				return true
			}
		}
		return false
	}
	speaks := func(g grantedRole, p string) bool {
		for _, x := range g.protocols {
			if x == p {
				return true
			}
		}
		return false
	}

	minted, err := send("POST", fmt.Sprintf("%s/projects/%s/apps/%s/stages/%s/credentials", api, project, app, stage), token, obj{"label": "smoke"}, nil)
	if err != nil {
		return err
	}
	key := str(minted.json, "key")
	shown := "aip_… (a platform key)"
	if key == "" {
		shown = minted.body
	}
	add("developer key (POST …/credentials)", minted.status == 201 && strings.HasPrefix(key, "aip_"), shown)
	if key == "" {
		return nil
	}

	// ---- L3 (§9) ----
	needed := []string{geographyHeader, prefix + "project", prefix + "app", prefix + "stage"}
	headersOK := func(r result) bool {
		for _, h := range needed {
			if r.headers.Get(h) == "" {
				return false
			}
		}
		return r.headers.Get(prefix+"project") == project && r.headers.Get(prefix+"app") == app && r.headers.Get(prefix+"stage") == stage
	}
	headerNote := func(r result) string {
		if headersOK(r) {
			return fmt.Sprintf("[%s: %s; %s/%s/%s]", geographyHeader, r.headers.Get(geographyHeader), project, app, stage)
		}
		var missing []string
		for _, h := range needed {
			if r.headers.Get(h) == "" {
				missing = append(missing, h)
			}
		}
		return "[missing §9.6 headers: " + strings.Join(missing, ", ") + "]"
	}

	listed, err := send("GET", openai+"/models", key, nil, nil)
	if err != nil {
		return err
	}
	ids := map[string]bool{}
	var idList, missing []string
	if data, ok := at(listed.json, "data").([]any); ok {
		for _, m := range data {
			ids[str(m, "id")] = true
			idList = append(idList, str(m, "id"))
		}
	}
	for _, g := range granted {
		if !ids[g.role] {
			missing = append(missing, g.role)
		}
	}
	detail = strings.Join(idList, ", ")
	if len(missing) > 0 {
		detail += "; missing " + strings.Join(missing, ", ")
	}
	add("GET openai/v1/models = the grant (§9.3)", listed.status == 200 && len(missing) == 0, detail)

	for _, g := range granted {
		if !speaks(g, "openai.chat") || !called(g.role) {
			continue
		}
		chat, err := send("POST", openai+"/chat/completions", key, obj{
			"model":      g.role,
			"messages":   []any{obj{"role": "user", "content": "Say hello to " + g.role + "."}},
			"max_tokens": maxTokens,
		}, nil)
		if err != nil {
			return err
		}
		text := str(chat.json, "choices", 0, "message", "content")
		if chat.status == 200 && text == "" {
			add("openai chat · "+g.role, false, empty(str(chat.json, "choices", 0, "finish_reason")))
		} else if chat.status == 200 {
			add("openai chat · "+g.role, headersOK(chat), fmt.Sprintf("%q %s", short(text), headerNote(chat)))
		} else {
			add("openai chat · "+g.role, false, fmt.Sprintf("%d %s", chat.status, short(chat.body)))
		}
	}

	var messagesRole string
	for _, g := range granted {
		if speaks(g, "anthropic.messages") && called(g.role) {
			messagesRole = g.role
			break
		}
	}
	if anthropic == "" || messagesRole == "" {
		add("anthropic messages", true, "skipped: no granted model speaks anthropic.messages")
		return nil
	}
	msg, err := send("POST", anthropic+"/v1/messages", "", obj{
		"model":      messagesRole,
		"max_tokens": maxTokens,
		"messages":   []any{obj{"role": "user", "content": "Say hello to " + messagesRole + "."}},
	}, map[string]string{"x-api-key": key, "anthropic-version": "2023-06-01"})
	if err != nil {
		return err
	}
	// content is a list of blocks; a reasoning model puts a "thinking" block first, so take the first "text" block.
	text := ""
	if blocks, ok := at(msg.json, "content").([]any); ok {
		for _, b := range blocks {
			if str(b, "type") == "text" {
				text = str(b, "text")
				break
			}
		}
	}
	if msg.status == 200 && text == "" {
		add("anthropic messages · "+messagesRole, false, empty(str(msg.json, "stop_reason")))
	} else if msg.status == 200 {
		add("anthropic messages · "+messagesRole, headersOK(msg), fmt.Sprintf("%q %s", short(text), headerNote(msg)))
	} else {
		add("anthropic messages · "+messagesRole, false, fmt.Sprintf("%d %s", msg.status, short(msg.body)))
	}
	return nil
}

func main() {
	baseURL := os.Getenv("AIP_URL")
	if len(os.Args) > 1 {
		baseURL = os.Args[1]
	}
	if baseURL == "" {
		baseURL = "http://localhost:7701"
	}
	baseURL = strings.TrimRight(baseURL, "/")
	user := os.Getenv("AIP_USER")
	if len(os.Args) > 2 {
		user = os.Args[2]
	}
	if err := run(baseURL, user); err != nil {
		add("(stopped)", false, err.Error())
	}
	fmt.Println()
	fmt.Printf("ai-platform/1 smoke (Go) against %s\n", baseURL)
	width := 0
	for _, r := range rows {
		if n := len([]rune(r.step)); n > width {
			width = n
		}
	}
	failed := 0
	for _, r := range rows {
		fmt.Printf("  %s  %s%s  %s\n", mark(r.ok), r.step, strings.Repeat(" ", width-len([]rune(r.step))), r.detail)
		if !r.ok {
			failed++
		}
	}
	if failed == 0 {
		fmt.Printf("  %d checks, all passed\n", len(rows))
	} else {
		fmt.Printf("  %d of %d checks failed\n", failed, len(rows))
		os.Exit(1)
	}
}
