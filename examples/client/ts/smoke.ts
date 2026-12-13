// ai-platform/1 smoke client (TypeScript). Plain fetch, no SDK, so every step is visible.
//
//   npm install && npx tsx smoke.ts http://localhost:7701 [username]
//
// The same steps as the .NET and Go clients:
//   discovery (§6) → sign in with the device flow (§7) → project, app, dev stage, developer key (§8)
//   → GET models (§9.3) → one chat call per granted model on the OpenAI path → one call on the
//   Anthropic path → the response headers of §9.6 on every call → a pass/fail table.
//
// Signing in: against the Agentics emulator the client approves its own device code through the
// emulator's demo extension (/x/agentics/demo/device/approve), which a real platform does not have;
// anywhere else it prints the code and waits for a person.

type Json = any;
type Result = { status: number; body: string; json: Json; headers: Headers };

const baseUrl = (process.argv[2] ?? process.env.AIP_URL ?? "http://localhost:7701").replace(/\/+$/, "");
const wantedUser = process.argv[3] ?? process.env.AIP_USER;
// AIP_MODELS=chat-fast,chat: call only these granted roles (the grant still asks for every model). Unset: call them all.
const onlyModels = (process.env.AIP_MODELS ?? "").split(",").map(s => s.trim()).filter(s => s);
const called = (role: string) => onlyModels.length === 0 || onlyModels.includes(role);
const rows: { step: string; ok: boolean; detail: string }[] = [];
const row = (step: string, ok: boolean, detail: string) => {
  rows.push({ step, ok, detail });
  console.error(`${ok ? "pass" : "FAIL"}  ${step}  ${detail}`);
};
const short = (s: string | undefined | null) => {
  const t = (s ?? "").replace(/\s+/g, " ");
  return t.length > 70 ? t.slice(0, 70) + "…" : t;
};
// Room for a reasoning model to think and still answer; at 40 it spent everything thinking and returned no text.
const MAX_TOKENS = 1024;
// A 200 without text is a failure, and the usual cause is a reasoning model that spent the whole budget thinking.
const empty = (reason: string | undefined) =>
  `200 but no text (stop: ${reason ?? "?"}) — a reasoning model may have spent all ${MAX_TOKENS} max_tokens on thinking`;

async function send(method: string, url: string, bearer?: string, body?: Json, extra?: Record<string, string>): Promise<Result> {
  const headers: Record<string, string> = { ...extra };
  if (bearer) headers.authorization = `Bearer ${bearer}`;
  if (body !== undefined) headers["content-type"] = "application/json";
  const response = await fetch(url, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) });
  const text = await response.text();
  let json: Json = undefined;
  try { json = text ? JSON.parse(text) : undefined; } catch { /* not JSON */ }
  return { status: response.status, body: text, json, headers: response.headers };
}

async function get(url: string, bearer?: string): Promise<Json> {
  const r = await send("GET", url, bearer);
  if (r.status !== 200) throw new Error(`GET ${url}: ${r.status} ${short(r.body)}`);
  return r.json;
}

async function postForm(url: string, form: Record<string, string>): Promise<Result> {
  const response = await fetch(url, { method: "POST", body: new URLSearchParams(form) });
  const text = await response.text();
  return { status: response.status, body: text, json: JSON.parse(text), headers: response.headers };
}

async function run() {
  // ---- L0 discovery (§6) ----
  const discovery = await get(`${baseUrl}/.well-known/ai-platform`);
  row("discovery", discovery.contract === "ai-platform/1", `contract ${discovery.contract}, platform "${discovery.platform?.name}"`);
  const auth = discovery.auth;
  const api: string = discovery.controlPlane.url;
  const openai: string = discovery.inference.openai.baseUrl;
  const anthropic: string | undefined = discovery.inference?.anthropic?.baseUrl;
  const geographyHeader: string = discovery.dataBoundary?.servedGeographyHeader ?? "ai-platform-geography";
  const prefix: string = discovery.callerContext?.headerPrefix ?? "ai-platform-";

  // ---- L1 sign-in: device flow (§7, RFC 8628) ----
  let deviceEndpoint: string, tokenEndpoint: string;
  if (auth.brokered) {
    deviceEndpoint = auth.deviceAuthorizationEndpoint;
    tokenEndpoint = auth.tokenEndpoint;
  } else {
    const oidc = await get(`${auth.issuer}/.well-known/openid-configuration`);
    deviceEndpoint = oidc.device_authorization_endpoint;
    tokenEndpoint = oidc.token_endpoint;
  }
  const form: Record<string, string> = { client_id: auth.clientId, scope: auth.scopes.develop };
  if (auth.resource) form.resource = auth.resource;
  const device = await postForm(deviceEndpoint, form);
  if (device.status !== 200) throw new Error(`device authorization: ${device.status} ${short(device.body)}`);
  const demo = discovery.extensions?.agentics?.demo === true;
  if (demo) {
    const who = wantedUser ?? (await get(`${baseUrl}/x/agentics/demo/users`)).users[0].username;
    const approve = await send("POST", `${baseUrl}/x/agentics/demo/device/approve`, undefined, { userCode: device.json.user_code, username: who });
    if (approve.status >= 300) throw new Error(`demo approval: ${approve.status} ${approve.body}`);
  } else {
    console.error(`Open ${device.json.verification_uri_complete ?? device.json.verification_uri} and enter ${device.json.user_code}`);
  }
  let token: string | undefined;
  for (let i = 0; !token && i < 120; i++) {
    const tokenForm: Record<string, string> = {
      grant_type: "urn:ietf:params:oauth:grant-type:device_code",
      device_code: device.json.device_code,
      client_id: auth.clientId,
    };
    if (auth.resource) tokenForm.resource = auth.resource;
    const r = await postForm(tokenEndpoint, tokenForm);
    if (r.status === 200) token = r.json.access_token;
    else if (r.json.error === "authorization_pending" || r.json.error === "slow_down")
      await new Promise(res => setTimeout(res, demo ? 200 : (device.json.interval ?? 5) * 1000));
    else throw new Error(`token: ${r.body}`);
  }
  if (!token) throw new Error("the device code was not approved in time");
  const me = await get(`${api}/me`, token);
  row("sign-in (device flow)", true, `${me.username}${demo ? " (approved through the emulator's demo extension)" : ""}`);

  // ---- L2: catalogue, project, app, dev stage, developer key (§8) ----
  const catalogue = await get(`${api}/models`, token);
  const models: Json[] = catalogue.models;
  row("catalogue (GET /api/v1/models)", models.length > 0, models.map(m => `${m.id} [${m.geography.join(",")}]`).join(", "));

  const project = "smoke", app = "smoke-client", stage = "dev";
  const created = await send("POST", `${api}/projects`, token, { id: project, displayName: "Smoke test" });
  if (created.status !== 201 && created.status !== 409) throw new Error(`create project: ${created.status} ${created.body}`);
  const putApp = await send("PUT", `${api}/projects/${project}/apps/${app}`, token, { displayName: "Smoke client" });
  if (putApp.status !== 200 && putApp.status !== 201) throw new Error(`put app: ${putApp.status} ${putApp.body}`);
  // One role per catalogue model, so the grant (and GET models) shows every upstream, plus the well-known "chat"
  // (once: a catalogue may have a model called "chat" itself, and a role listed twice is refused).
  const roles = [...new Set([...models.map(m => m.id as string), "chat"])].map(name => ({ name }));
  const grant = await send("PUT", `${api}/projects/${project}/apps/${app}/stages/${stage}`, token, { roles });
  const reasons = (grant.json?.reasons ?? []).map((r: Json) => r.message).join("; ");
  row("grant (PUT …/stages/dev)", grant.json?.status === "active", `status ${grant.json?.status}${reasons ? "; " + reasons : ""}`);
  const granted = Object.entries(grant.json?.roles ?? {}).map(([role, g]: [string, Json]) => ({ role, model: g.model as string, protocols: g.protocols as string[] }))
    .sort((a, b) => (a.role < b.role ? -1 : a.role > b.role ? 1 : 0));   // by role, ordinal: the same order as the .NET and Go clients
  const minted = await send("POST", `${api}/projects/${project}/apps/${app}/stages/${stage}/credentials`, token, { label: "smoke" });
  const key: string | undefined = minted.json?.key;
  row("developer key (POST …/credentials)", minted.status === 201 && !!key?.startsWith("aip_"), key ? "aip_… (a platform key)" : minted.body);
  if (!key) return;

  // ---- L3 (§9) ----
  const headersOk = (r: Result) =>
    [geographyHeader, prefix + "project", prefix + "app", prefix + "stage"].every(h => r.headers.get(h) !== null) &&
    r.headers.get(prefix + "project") === project && r.headers.get(prefix + "app") === app && r.headers.get(prefix + "stage") === stage;
  const headerNote = (r: Result) => headersOk(r)
    ? `[${geographyHeader}: ${r.headers.get(geographyHeader)}; ${project}/${app}/${stage}]`
    : `[missing §9.6 headers: ${[geographyHeader, prefix + "project", prefix + "app", prefix + "stage"].filter(h => r.headers.get(h) === null).join(", ")}]`;

  const listed = await send("GET", `${openai}/models`, key);
  const ids: string[] = (listed.json?.data ?? []).map((m: Json) => m.id);
  const missing = granted.map(g => g.role).filter(r => !ids.includes(r));
  row("GET openai/v1/models = the grant (§9.3)", listed.status === 200 && missing.length === 0, ids.join(", ") + (missing.length ? `; missing ${missing.join(", ")}` : ""));

  for (const g of granted.filter(g => g.protocols.includes("openai.chat") && called(g.role))) {
    const chat = await send("POST", `${openai}/chat/completions`, key, {
      model: g.role, messages: [{ role: "user", content: `Say hello to ${g.role}.` }], max_tokens: MAX_TOKENS,
    });
    const choice = chat.json?.choices?.[0];
    const text: string | undefined = choice?.message?.content;
    row(`openai chat · ${g.role}`, chat.status === 200 && !!text && headersOk(chat),
      chat.status !== 200 ? `${chat.status} ${short(chat.body)}` : !text ? empty(choice?.finish_reason) : `"${short(text)}" ${headerNote(chat)}`);
  }

  const messagesRole = granted.find(g => g.protocols.includes("anthropic.messages") && called(g.role));
  if (!anthropic || !messagesRole) row("anthropic messages", true, "skipped: no granted model speaks anthropic.messages");
  else {
    const r = await send("POST", `${anthropic}/v1/messages`, undefined, {
      model: messagesRole.role, max_tokens: MAX_TOKENS, messages: [{ role: "user", content: `Say hello to ${messagesRole.role}.` }],
    }, { "x-api-key": key, "anthropic-version": "2023-06-01" });
    // content is a list of blocks; a reasoning model puts a "thinking" block first, so take the first "text" block.
    const text: string | undefined = (r.json?.content ?? []).find((b: Json) => b?.type === "text")?.text;
    row(`anthropic messages · ${messagesRole.role}`, r.status === 200 && !!text && headersOk(r),
      r.status !== 200 ? `${r.status} ${short(r.body)}` : !text ? empty(r.json?.stop_reason) : `"${short(text)}" ${headerNote(r)}`);
  }
}

try { await run(); } catch (e) { row("(stopped)", false, (e as Error).message); }

console.log();
console.log(`ai-platform/1 smoke (TypeScript) against ${baseUrl}`);
const width = Math.max(...rows.map(r => r.step.length));
for (const r of rows) console.log(`  ${r.ok ? "pass" : "FAIL"}  ${r.step.padEnd(width)}  ${r.detail}`);
const failed = rows.filter(r => !r.ok).length;
console.log(failed === 0 ? `  ${rows.length} checks, all passed` : `  ${failed} of ${rows.length} checks failed`);
process.exitCode = failed === 0 ? 0 : 1;
