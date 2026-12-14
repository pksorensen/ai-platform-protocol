// ai-platform/1 smoke client (.NET). Plain HTTP, no SDK, so every step is visible.
//
//   dotnet run smoke.cs -- http://localhost:7701 [username]
//
// The same steps as the TypeScript and Go clients:
//   discovery (§6) → sign in with the device flow (§7) → project, app, dev stage, developer key (§8)
//   → GET models (§9.3) → one chat call per granted model on the OpenAI path → one call on the
//   Anthropic path → the response headers of §9.6 on every call → a pass/fail table.
//
// Signing in: the device flow needs a person to approve the code. Against the Agentics emulator the
// client approves it itself through the emulator's demo extension (/x/agentics/demo/device/approve),
// which a real platform does not have; anywhere else it prints the code and waits.
#:property PublishAot=false
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;

var baseUrl = (args.Length > 0 ? args[0] : Environment.GetEnvironmentVariable("AIP_URL") ?? "http://localhost:7701").TrimEnd('/');
var wantedUser = args.Length > 1 ? args[1] : Environment.GetEnvironmentVariable("AIP_USER");
// AIP_MODELS=chat-fast,chat: call only these granted roles (the grant still asks for every model). Unset: call them all.
var onlyModels = (Environment.GetEnvironmentVariable("AIP_MODELS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToHashSet();
bool Called(string role) => onlyModels.Count == 0 || onlyModels.Contains(role);
// Room for a reasoning model to think and still answer; at 40 it spent everything thinking and returned no text.
const int MaxTokens = 1024;
var http = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
var rows = new List<(string Step, bool Ok, string Detail)>();
void Row(string step, bool ok, string detail) { rows.Add((step, ok, detail)); Console.Error.WriteLine($"{(ok ? "pass" : "FAIL")}  {step}  {detail}"); }

try { await Run(); }
catch (Exception e) { Row("(stopped)", false, e.Message); }

Console.WriteLine();
Console.WriteLine($"ai-platform/1 smoke (.NET) against {baseUrl}");
var width = rows.Max(r => r.Step.Length);
foreach (var (step, ok, detail) in rows) Console.WriteLine($"  {(ok ? "pass" : "FAIL")}  {step.PadRight(width)}  {detail}");
var failed = rows.Count(r => !r.Ok);
Console.WriteLine(failed == 0 ? $"  {rows.Count} checks, all passed" : $"  {failed} of {rows.Count} checks failed");
return failed == 0 ? 0 : 1;

async Task Run()
{
    // ---- L0 discovery (§6) ----
    var discovery = await Get($"{baseUrl}/.well-known/ai-platform");
    var contract = (string?)discovery["contract"];
    Row("discovery", contract == "ai-platform/1", $"contract {contract}, platform \"{discovery["platform"]?["name"]}\"");
    var auth = discovery["auth"]!;
    var api = (string)discovery["controlPlane"]!["url"]!;
    var openai = (string)discovery["inference"]!["openai"]!["baseUrl"]!;
    var anthropic = (string?)discovery["inference"]?["anthropic"]?["baseUrl"];
    var geographyHeader = (string?)discovery["dataBoundary"]?["servedGeographyHeader"] ?? "ai-platform-geography";
    var prefix = (string?)discovery["callerContext"]?["headerPrefix"] ?? "ai-platform-";

    // ---- L1 sign-in: device flow (§7, RFC 8628) ----
    string deviceEndpoint, tokenEndpoint;
    if ((bool?)auth["brokered"] == true)
    {
        deviceEndpoint = (string)auth["deviceAuthorizationEndpoint"]!;
        tokenEndpoint = (string)auth["tokenEndpoint"]!;
    }
    else
    {
        var oidc = await Get($"{auth["issuer"]}/.well-known/openid-configuration");
        deviceEndpoint = (string)oidc["device_authorization_endpoint"]!;
        tokenEndpoint = (string)oidc["token_endpoint"]!;
    }
    var clientId = (string)auth["clientId"]!;
    var resource = (string?)auth["resource"];
    var scope = (string)auth["scopes"]!["develop"]!;
    var form = new Dictionary<string, string> { ["client_id"] = clientId, ["scope"] = scope };
    if (resource is not null) form["resource"] = resource;
    var device = await PostForm(deviceEndpoint, form);
    var userCode = (string)device["user_code"]!;
    var demo = discovery["extensions"]?["agentics"] is { } x && (bool?)x["demo"] == true;
    if (demo)
    {
        var who = wantedUser ?? (string)(await Get($"{baseUrl}/x/agentics/demo/users"))["users"]![0]!["username"]!;
        var approve = await http.PostAsJsonAsync($"{baseUrl}/x/agentics/demo/device/approve", new { userCode, username = who });
        if (!approve.IsSuccessStatusCode) throw new Exception($"demo approval: {(int)approve.StatusCode} {await approve.Content.ReadAsStringAsync()}");
    }
    else Console.Error.WriteLine($"Open {device["verification_uri_complete"] ?? device["verification_uri"]} and enter {userCode}");
    var interval = (int?)device["interval"] ?? 5;
    string? token = null;
    for (var i = 0; token is null && i < 120; i++)
    {
        var tokenForm = new Dictionary<string, string>
        {
            ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
            ["device_code"] = (string)device["device_code"]!,
            ["client_id"] = clientId,
        };
        if (resource is not null) tokenForm["resource"] = resource;
        var response = await http.PostAsync(tokenEndpoint, new FormUrlEncodedContent(tokenForm));
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync())!;
        if (response.IsSuccessStatusCode) token = (string)body["access_token"]!;
        else if ((string?)body["error"] is "authorization_pending" or "slow_down") await Task.Delay(TimeSpan.FromSeconds(demo ? 0.2 : interval));
        else throw new Exception($"token: {body.ToJsonString()}");
    }
    if (token is null) throw new Exception("the device code was not approved in time");
    var me = await Get($"{api}/me", token);
    Row("sign-in (device flow)", true, $"{me["username"]}{(demo ? " (approved through the emulator's demo extension)" : "")}");

    // ---- L2: catalogue, project, app, dev stage, developer key (§8) ----
    var catalogue = await Get($"{api}/models", token);
    var models = catalogue["models"]!.AsArray().Select(m => (JsonObject)m!).ToList();
    Row("catalogue (GET /api/v1/models)", models.Count > 0, string.Join(", ", models.Select(m => $"{m["id"]} [{string.Join(",", m["geography"]!.AsArray())}]")));

    const string project = "smoke", app = "smoke-client", stage = "dev";
    var created = await Send(HttpMethod.Post, $"{api}/projects", token, new JsonObject { ["id"] = project, ["displayName"] = "Smoke test" });
    if (created.Status is not (201 or 409)) throw new Exception($"create project: {created.Status} {created.Body}");
    var putApp = await Send(HttpMethod.Put, $"{api}/projects/{project}/apps/{app}", token, new JsonObject { ["displayName"] = "Smoke client" });
    if (putApp.Status is not (200 or 201)) throw new Exception($"put app: {putApp.Status} {putApp.Body}");
    // One role per catalogue model, so the grant (and GET models) shows every upstream, plus the well-known "chat"
    // (once: a catalogue may have a model called "chat" itself, and a role listed twice is refused).
    var roles = new JsonArray(models.Select(m => (string)m["id"]!).Append("chat").Distinct().Select(name => (JsonNode)new JsonObject { ["name"] = name }).ToArray());
    var grant = await Send(HttpMethod.Put, $"{api}/projects/{project}/apps/{app}/stages/{stage}", token, new JsonObject { ["roles"] = roles });
    var grantBody = JsonNode.Parse(grant.Body)!;
    var status = (string?)grantBody["status"];
    Row("grant (PUT …/stages/dev)", status == "active", $"status {status}{Reasons(grantBody)}");
    var granted = grantBody["roles"] is JsonObject r ? r.Select(kv => (Role: kv.Key, Model: (string)kv.Value!["model"]!,
        Protocols: kv.Value!["protocols"]!.AsArray().Select(p => (string)p!).ToList())).OrderBy(g => g.Role, StringComparer.Ordinal).ToList() : [];
    var minted = await Send(HttpMethod.Post, $"{api}/projects/{project}/apps/{app}/stages/{stage}/credentials", token, new JsonObject { ["label"] = "smoke" });
    var key = (string?)JsonNode.Parse(minted.Body)?["key"];
    Row("developer key (POST …/credentials)", minted.Status == 201 && key?.StartsWith("aip_") == true, key is null ? minted.Body : "aip_… (a platform key)");
    if (key is null) return;

    // ---- L3 (§9) ----
    var listed = await Send(HttpMethod.Get, $"{openai}/models", key, null);
    var ids = JsonNode.Parse(listed.Body)?["data"]?.AsArray().Select(m => (string)m!["id"]!).ToList() ?? [];
    var expected = granted.Select(g => g.Role).ToList();
    Row("GET openai/v1/models = the grant (§9.3)", listed.Status == 200 && expected.All(ids.Contains),
        $"{string.Join(", ", ids)}{(expected.All(ids.Contains) ? "" : $"; missing {string.Join(", ", expected.Except(ids))}")}");

    foreach (var (role, model, protocols) in granted.Where(g => g.Protocols.Contains("openai.chat") && Called(g.Role)))
    {
        var chat = await Send(HttpMethod.Post, $"{openai}/chat/completions", key, new JsonObject
        {
            ["model"] = role,
            ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = $"Say hello to {role}." }),
            ["max_tokens"] = MaxTokens,
        });
        var choice = JsonNode.Parse(chat.Body)?["choices"]?[0];
        var text = (string?)choice?["message"]?["content"];
        Row($"openai chat · {role}", chat.Status == 200 && !string.IsNullOrEmpty(text) && Headers(chat, out _),
            chat.Status != 200 ? $"{chat.Status} {Short(chat.Body)}"
            : string.IsNullOrEmpty(text) ? Empty((string?)choice?["finish_reason"])
            : $"\"{Short(text)}\" {HeaderNote(chat)}");
    }

    var messagesRole = granted.FirstOrDefault(g => g.Protocols.Contains("anthropic.messages") && Called(g.Role));
    if (anthropic is null || messagesRole.Role is null)
        Row("anthropic messages", true, "skipped: no granted model speaks anthropic.messages");
    else
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"{anthropic}/v1/messages")
        {
            Content = new StringContent(new JsonObject
            {
                ["model"] = messagesRole.Role,
                ["max_tokens"] = MaxTokens,
                ["messages"] = new JsonArray(new JsonObject { ["role"] = "user", ["content"] = $"Say hello to {messagesRole.Role}." }),
            }.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("x-api-key", key);
        request.Headers.Add("anthropic-version", "2023-06-01");
        var response = await http.SendAsync(request);
        var result = new Result((int)response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers);
        // content is a list of blocks; a reasoning model puts a "thinking" block first, so take the first "text" block.
        var message = JsonNode.Parse(result.Body);
        var text = (string?)(message?["content"] as JsonArray)?.FirstOrDefault(b => (string?)b?["type"] == "text")?["text"];
        Row($"anthropic messages · {messagesRole.Role}", result.Status == 200 && !string.IsNullOrEmpty(text) && Headers(result, out _),
            result.Status != 200 ? $"{result.Status} {Short(result.Body)}"
            : string.IsNullOrEmpty(text) ? Empty((string?)message?["stop_reason"])
            : $"\"{Short(text)}\" {HeaderNote(result)}");
    }

    bool Headers(Result result, out List<string> missing)
    {
        missing = new[] { geographyHeader, prefix + "project", prefix + "app", prefix + "stage" }.Where(h => result.Header(h) is null).ToList();
        return missing.Count == 0 && result.Header(prefix + "project") == project && result.Header(prefix + "app") == app && result.Header(prefix + "stage") == stage;
    }
    string HeaderNote(Result result) => Headers(result, out var missing)
        ? $"[{geographyHeader}: {result.Header(geographyHeader)}; {project}/{app}/{stage}]"
        : $"[missing §9.6 headers: {string.Join(", ", missing)}]";
}

// A 200 without text is a failure, and the usual cause is a reasoning model that spent the whole budget thinking.
static string Empty(string? reason) => $"200 but no text (stop: {reason ?? "?"}) — a reasoning model may have spent all {MaxTokens} max_tokens on thinking";

static string Reasons(JsonNode grant) => grant["reasons"] is JsonArray { Count: > 0 } reasons
    ? "; " + string.Join("; ", reasons.Select(r => (string?)r!["message"])) : "";

static string Short(string? s) { s = (s ?? "").ReplaceLineEndings(" "); return s.Length > 70 ? s[..70] + "…" : s; }

async Task<JsonNode> Get(string url, string? bearer = null)
{
    var result = await Send(HttpMethod.Get, url, bearer, null);
    if (result.Status != 200) throw new Exception($"GET {url}: {result.Status} {Short(result.Body)}");
    return JsonNode.Parse(result.Body)!;
}

async Task<JsonNode> PostForm(string url, Dictionary<string, string> form)
{
    var response = await http.PostAsync(url, new FormUrlEncodedContent(form));
    var body = await response.Content.ReadAsStringAsync();
    if (!response.IsSuccessStatusCode) throw new Exception($"POST {url}: {(int)response.StatusCode} {Short(body)}");
    return JsonNode.Parse(body)!;
}

async Task<Result> Send(HttpMethod method, string url, string? bearer, JsonNode? body)
{
    var request = new HttpRequestMessage(method, url);
    if (bearer is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
    if (body is not null) request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
    var response = await http.SendAsync(request);
    return new Result((int)response.StatusCode, await response.Content.ReadAsStringAsync(), response.Headers);
}

record Result(int Status, string Body, HttpResponseHeaders ResponseHeaders)
{
    public string? Header(string name) => ResponseHeaders.TryGetValues(name, out var v) ? string.Join(",", v) : null;
}
