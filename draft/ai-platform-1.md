# AI Platform Protocol 1.0

```
Contract identifier:  ai-platform/1
Document:             AI Platform Protocol 1.0, Draft 1
Date:                 2026-12-07
Status:               Draft. Not for implementation without review.
```

## Abstract

This document specifies the AI Platform Protocol, an HTTP protocol between an organisation's
**AI platform** and the software that uses it. An AI platform is a gateway in front of one or more
model providers that registers each consuming application, grants it a set of models under a
policy, issues it its own credential, and attributes every token it spends.

The protocol has four surfaces:

- a **discovery document** at a well-known URI;
- **sign-in** for people and pipelines, built on OAuth 2.0 device authorization (RFC 8628) and
  token exchange (RFC 8693);
- a **control plane**, where a client *requests* access for an application and the platform
  *grants* it;
- a **data plane** at fixed paths, compatible with the OpenAI API and the Anthropic Messages API, so
  unmodified SDKs and tools work against it.

Any client can implement it: a command-line tool, a CI script, an infrastructure-as-code provider,
or an orchestration framework. Any platform can implement it: a purpose-built gateway, an API
management product with a small control-plane service beside it, or a partner's hosted offering.

## Status of This Document

This is Draft 1 of version 1.0 of the protocol, contract identifier `ai-platform/1`, dated
2026-12-07. Open questions are listed in Appendix A. Comments on this draft are
welcome.

The registries in §19 are *proposed*. No identifier in this document has been registered with IANA,
and the namespace URI `https://aip.example/ns/` is a placeholder.

All organisations, people, hosts and identifiers in the examples are fictional:

| Literal | Value |
| --- | --- |
| Platform operator | Tangkraft |
| Platform URL | `https://ai.tangkraft.test` |
| Identity provider issuer | `https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0` |
| Platform audience | `api://ai.tangkraft.test/ai` |
| Public client id (CLI and developer tools) | `7c1e0000-0000-4000-8000-0000000000c1` |
| Platform administrator | Anders Berg, `anders.berg@tangkraft.test` |
| Application developer | Mikkel Lund, `mikkel.lund@tangkraft.test` |
| Projects | `kundeservice` (tier `standard`), `udvikling` (tier `experiment`) |
| Applications | `support-assistant`, `ticket-worker`, `coding-agent` |
| Model roles | `chat`, `chat-small`, `code`, `embed` |
| Platform models | `chat-eu`, `chat-small-eu`, `code-eu`, `embed-eu`, `chat-global` |
| CI subjects | `repo:tangkraft/kundeservice:ref:refs/heads/main`, `…:pull_request`, `…:environment:prod` |

## Table of Contents

1. Introduction
2. Conventions and Terminology
3. Actors
4. Protocol Overview (with four flows)
5. Common Rules
6. Discovery (L0)
7. Sign-in for People and Pipelines (L1)
8. Control Plane (L2)
9. Data Plane (L3)
10. Model Roles and Platform Models
11. Stages
12. Data Boundary
13. Recording and Replay
14. Usage Attribution
15. Client Configuration Binding (RECOMMENDED)
16. Conformance
17. Security Considerations
18. Privacy Considerations
19. Proposed Registries
20. References

Appendix A. Open issues
Appendix B. Diagrams (informative)

---

## 1. Introduction

### 1.1 Problem

Organisations that adopt language models quickly accumulate applications that each hold a provider
key, choose a concrete model name, and send data to wherever that provider happens to run. Nobody
can say which application spends what, a leaked key is shared by many applications, moving to a
different model means redeploying every application, and data residency is a label rather than a
checked property.

The usual fix is a central gateway. A gateway alone does not fix *onboarding*: how an application
gets its own credential, under which policy, approved by whom, and how a developer, a CI job and a
deployed workload each obtain the right credential without anyone copying secrets around.

### 1.2 Approach

The protocol separates four concerns, each on its own surface:

| Surface | Purpose | Called by |
| --- | --- | --- |
| **L0 Discovery** | What this platform is, which surfaces it serves, where to sign in | everyone, anonymously |
| **L1 Sign-in** | Prove who a person or a pipeline is | developer tools, deploying clients |
| **L2 Control plane** | Register applications, receive grants, obtain credentials | developer tools, deploying clients, administrators |
| **L3 Data plane** | Run inference | applications (workloads) |

Five design principles constrain everything below:

1. **One URL.** A client is configured with the platform URL and nothing else. All other locations
   are discovered or derived from fixed paths.
2. **Applications talk to a platform, never to a provider.** Providers are hidden behind the
   platform; their model identifiers never reach a client.
3. **The client requests; the platform grants.** Nothing a client sends is self-granting. Every
   requirement it states is either met, capped with a reason, or refused with a reason.
4. **No shared keys.** Every credential identifies one application registration, plus one person for
   developer credentials.
5. **The registration is the kill switch.** Suspending a registration stops every credential issued
   for it, whatever its type, within a bounded time.

### 1.3 Non-goals

The protocol does not define:

- how a platform selects, prices or routes to upstream providers;
- the platform's administrative user interface;
- the format of recorded scenario files (§13);
- how a client stores its tokens, beyond the requirements in §18;
- billing. Usage is reported in tokens; cost is the platform's business.

---

## 2. Conventions and Terminology

### 2.1 Requirements language

The key words "MUST", "MUST NOT", "REQUIRED", "SHALL", "SHALL NOT", "SHOULD", "SHOULD NOT",
"RECOMMENDED", "NOT RECOMMENDED", "MAY", and "OPTIONAL" in this document are to be interpreted as
described in BCP 14 [RFC2119] [RFC8174] when, and only when, they appear in all capitals, as shown
here.

### 2.2 Notation

- `{platform}` denotes the platform URL, for example `https://ai.tangkraft.test`.
- `{cp}` denotes the control-plane base, `{platform}/api/v1`.
- JSON examples may contain `…` for elided content and `//` comments; neither is valid on the wire.
- Durations are ISO 8601 durations (`PT12H`). Timestamps are RFC 3339 in UTC (`2027-03-07T00:00:00Z`).
- JSON member names defined by this protocol are camelCase. Members defined by OAuth
  specifications keep their RFC names inside OAuth messages.

### 2.3 Terminology

| Term | Definition |
| --- | --- |
| **Platform** | A gateway plus control plane plus model sources, operated by a platform team and reached at one platform URL. |
| **Platform URL** | The single origin (scheme, host, port) a client is configured with. It serves discovery and the data-plane paths, directly or by reverse proxy. |
| **Platform id** | The canonical form of the platform URL: scheme, lower-case host, port if not default; no path and no trailing slash. |
| **Project** | The unit of attribution, budget, membership and approval on a platform. |
| **Tier** | A platform-side policy template applied to a project: which platform models, limits, boundary, attestation floor, and whether recording is allowed. Tiers are not managed through this protocol. |
| **Application (app)** | A consuming workload as the platform knows it, identified by `(project, appId)`. |
| **Stage** | A platform-side lifecycle slot for an application: by default `dev`, `test` and `prod`. |
| **Registration** | The platform's record for `(project, appId, stage)`: the request, the grant, the credentials and the workload bindings. |
| **Request** | What a client asks for on behalf of an app at one stage. |
| **Grant** | The platform's answer to a request: `active`, `pending` or `denied`, with resolved models and enforced limits. |
| **Model role** | A name an app places in the `model` field of an inference request (`chat`, `code`, `embed`). Resolved by the platform per registration. In this document, "role" alone means an *actor role* (§3); a model role is always called a *model role*. |
| **Platform model** | A catalogue name owned by the platform (`chat-eu`, pinned `chat-eu@2026-12`). A model role resolves to exactly one platform model. |
| **Upstream model** | A provider's own model or deployment identifier. Never exposed by the protocol. |
| **Key** | An opaque bearer credential issued by the platform for one registration (and, for a developer key, one person). |
| **Workload token** | A JWT issued to a workload by an identity provider the platform trusts. |
| **Developer key** | A key issued at a stage that allows developer keys, bound to the person who requested it. |
| **Deployment key** | A key issued to a deployer for a workload, at any stage. |
| **Deployer binding** | A platform record stating which pipeline or person identity `(issuer, subject)` may register and obtain credentials in a project, per stage. |
| **Workload binding** | A platform record tying a workload identity `(issuer, subject)` to exactly one registration, so its workload tokens are accepted on the data plane. |
| **Data boundary** | A set of geographies a registration's data may be processed in. |
| **Attestation** | How the platform knows a source's geography: `declared`, `discovered`, `contractual` or `local`. |
| **Twin** | A platform instance running somewhere other than production, typically on a developer machine. Protocol-wise it is just another platform URL. |
| **Replay platform** | A platform that answers inference from recorded scenarios instead of real models (§13). |

---

## 3. Actors

| Actor | Who | Holds | Uses |
| --- | --- | --- | --- |
| **Platform** | The service implementing L0–L3. | Signing keys (when acting as token issuer), upstream provider secrets, the registration store. | — |
| **Operator** | The platform team, including administrators such as Anders Berg. | Admin-scoped tokens, obtained interactively with step-up authentication. | L2 administrative endpoints (approve, suspend, deployers, projects). |
| **Developer** | A person building an application, such as Mikkel Lund. | A refresh token with the develop scope; developer keys. | L1 device flow; L2 at stage `dev`. |
| **Deployer** | A pipeline (a CI job) or, where bound, a person deploying an application to `test` or `prod`. | A short-lived deploy-scoped token, usually obtained by token exchange from the CI system's own OIDC token. | L1 token exchange; L2 registration, credential and binding endpoints. |
| **Workload** | The running application. | One key, or a workload token. | L3 only. A workload never calls L2. |

A client program may act as several actors. A developer tool that starts an application locally
acts as the developer on L2 and hands the resulting key to the workload, which uses it on L3.

---

## 4. Protocol Overview

### 4.1 Surfaces and paths

```
                ┌───────────────────── platform URL  https://ai.tangkraft.test ──────────────────────┐
 anyone   ────▶ │ L0  GET /.well-known/ai-platform               discovery, anonymous, cacheable        │
 people,  ────▶ │ L1  device authorization + token (RFC 8628)    at the identity provider, or brokered  │
 pipelines      │     /oauth/token  (RFC 8693 token exchange)    the platform as token issuer           │
          ────▶ │ L2  /api/v1/...                             projects, apps, registrations, creds   │
 workloads ───▶ │ L3  /openai/v1/...   /anthropic/v1/...         inference (+ optional /mcp)            │
                └───────────────────────────────────────────────────────────────────────────────────────┘
```

### 4.2 Flow 1: a developer's first run

**Why this flow exists.** A developer should be able to run an app that uses AI with nothing but
the platform URL: no key to request by mail, no key to paste into a file, no copy of the
production key on a laptop. The developer signs in once, and the developer tool obtains a short-lived
key that belongs to that person and that app, works only at the `dev` stage, and is attributed to
the person in usage.

Mikkel Lund starts `support-assistant` on his laptop. His developer tool knows only the platform
URL, the project `kundeservice` and the model roles the app needs.

```
 Developer tool                 Platform                         Identity provider          Workload
 (on Mikkel's laptop)           ai.tangkraft.test              login.tangkraft.test       (local process)
      │                              │                                  │                       │
      │ GET /.well-known/ai-platform │                                  │                       │
      │─────────────────────────────▶│                                  │                       │
      │◀──── 200 discovery ──────────│  check: platform.id == origin    │                       │
      │                              │                                  │                       │
      │ device authorization request (client_id, scope=ai.develop, resource={platform})        │
      │ (to the IdP, or to the platform's broker when auth.brokered)    │                       │
      │────────────────────────────────────────────────────────────────▶│                       │
      │◀─────────── device_code, user_code, verification_uri ───────────│                       │
      │  shows "visit … and enter WDJB-MJHT"     Mikkel signs in in a browser                   │
      │ poll token endpoint (grant_type=device_code) ──────────────────▶│                       │
      │◀────────────────────────────── access + refresh token ──────────│                       │
      │                              │                                  │                       │
      │ GET /api/v1/me            │                                  │                       │
      │─────────────────────────────▶│ (member of kundeservice)         │                       │
      │ PUT …/apps/support-assistant │                                  │                       │
      │─────────────────────────────▶│                                  │                       │
      │ PUT …/stages/dev  {roles…}   │                                  │                       │
      │─────────────────────────────▶│ resolve roles, apply tier        │                       │
      │◀──── 200 grant: active ──────│ chat→chat-eu, embed→embed-eu     │                       │
      │ POST …/stages/dev/credentials│                                  │                       │
      │─────────────────────────────▶│ holder derived: developer        │                       │
      │◀──── 201 aip_… (12 h) ───────│                                  │                       │
      │                              │                                  │                       │
      │ start workload with OPENAI_BASE_URL={platform}/openai/v1, OPENAI_API_KEY=aip_…          │
      │────────────────────────────────────────────────────────────────────────────────────────▶│
      │                              │◀────────── POST /openai/v1/chat/completions model=chat ──│
      │                              │ key → registration (dev, Mikkel)                          │
      │                              │ chat → chat-eu → upstream; usage attributed to Mikkel     │
      │                              │───────────────── 200 + ai-platform-geography: SE ────────▶│
```

On the next start, the tool reuses the cached refresh token and, while it is valid, the cached
developer key. No step prompts in a non-interactive context: without a usable token the tool fails
with an instruction to sign in.

### 4.3 Flow 2: a CI deploy to production, with approval

**Why this flow exists.** It answers one question: how does an application that is deployed by a
pipeline get a credential for the platform, when the pipeline itself is not allowed to hold one? It
combines three requirements.

1. **No stored secrets in CI.** The pipeline proves who it is with the identity token its CI
   system already issues (OpenID Connect), and exchanges it for a short-lived platform token. The
   platform accepts only subjects an operator has bound in advance, to named stages: this
   repository, this protected environment, `prod`. Other repositories, branches and pull-request
   builds are refused.
2. **Production access to AI is a decision.** Whether an application may use production models,
   with which limits and inside which data boundary, is decided by the platform team, not by the
   application's own release process. Approval is given **once per grant**, not per deploy: once a
   grant is active, later deploys pass straight through, and only a request that widens the grant
   (a new model role, a wider boundary, higher limits, recording) asks again. Releasing new code
   remains the business of the CI system's own controls.
3. **Rotation without downtime.** A new key is staged, the workload is deployed with it, and only a
   successful deploy commits the new key and revokes the old one. A failed deploy leaves the running
   workload and its key untouched. A deploying client SHOULD reuse a valid key that is already in
   the target's secret store, so a key is minted when it nears expiry or on request, not on every
   deploy (§8.8.1).

Where the runtime can give the workload its own identity, the key disappears altogether: the
workload presents a workload token instead (§7.4, §9.2), and steps 3 to 6 below fall away.

The flow below shows the deployer choosing `wait`. The RECOMMENDED default is `fail`: stop, report
the approval link, and rerun after approval, so that no CI job holds a runner while a person decides
(§8.7).

The `kundeservice` repository deploys `support-assistant` to `prod` from a CI job running in the
protected environment `prod`. The project has a deployer binding for the exact subject
`repo:tangkraft/kundeservice:environment:prod`.

```
 CI job                         CI OIDC issuer           Platform                          Operator
 (environment: prod)            (token.actions…)         ai.tangkraft.test               (Anders Berg)
      │ request OIDC token, aud=api://ai.tangkraft.test/ai     │                                │
      │───────────────────────────▶│                             │                                │
      │◀──────── subject token ────│                             │                                │
      │ POST /oauth/token  grant_type=token-exchange                                              │
      │   subject_token=…, ai_project=kundeservice, ai_stage=prod, scope=ai.deploy               │
      │─────────────────────────────────────────────────────────▶│ issuer trusted? aud matches?   │
      │                                                          │ deployer binding (iss,sub)     │
      │                                                          │   exact, includes prod?        │
      │◀──────── platform token (15 min, stage=prod) ────────────│                                │
      │ PUT …/apps/support-assistant/stages/prod {roles…}        │                                │
      │─────────────────────────────────────────────────────────▶│ stage prod requires approval   │
      │◀──────── 202 grant: pending, approvalUrl, Retry-After ───│──── notification ─────────────▶│
      │ POST …/stages/prod/credentials                           │                                │
      │─────────────────────────────────────────────────────────▶│                                │
      │◀──────── 201 aip_… state=staged ─────────────────────────│ refused on L3 while pending    │
      │ deployer policy: fail | wait | continue                  │                                │
      │   (here: wait, polling GET …/stages/prod)                │◀── POST …/stages/prod/approve ─│
      │◀──────── 200 grant: active ──────────────────────────────│                                │
      │ write key into the target's secret store; deploy         │                                │
      │ POST …/credentials/{id}/commit   (only if deploy succeeded)                               │
      │─────────────────────────────────────────────────────────▶│ key live; replaced key revoked │
```

If the deploy step fails, the deployer does not commit, and the key the running workload uses is
left alone.

### 4.4 Flow 3: a workload calling inference

**Why this flow exists.** It is the only flow a running application takes part in, and it is
deliberately ordinary: an OpenAI- or Anthropic-compatible request with a key. Everything the
platform adds (attribution, the model-role lookup, limits, the data boundary) happens behind that
request, so existing SDKs and coding agents work unchanged.

```
 Workload                                     Platform                                  Upstream
      │ POST /anthropic/v1/messages                │                                        │
      │   Authorization: Bearer aip_…  model=code  │                                        │
      │───────────────────────────────────────────▶│ 1 credential → registration            │
      │                                            │ 2 registration status (kill switch)    │
      │                                            │ 3 code → code-eu (grant)               │
      │                                            │ 4 boundary: served geography ⊆ EU?     │
      │                                            │ 5 limits: tokens/minute, tokens/month  │
      │                                            │ 6 strip credential headers,            │
      │                                            │   add caller-context headers           │
      │                                            │───────────────────────────────────────▶│
      │                                            │◀───────────────────────────────────────│
      │◀── 200 + geography, project, app, stage ───│ 7 record usage (project, app, stage)   │
      │                                            │                                        │
      │ (later, over budget)                       │                                        │
      │───────────────────────────────────────────▶│                                        │
      │◀── 429 rate_limit_error / token_limit_exceeded, Retry-After: 37                     │
```

A workload that holds a workload token instead of a key sends the JWT in the same header; step 1
validates it against the trusted issuers and finds the workload binding.

### 4.5 Flow 4: key rotation

**Why this flow exists.** Keys must be replaceable on a schedule or after a leak, without a moment
where the running workload holds a key the platform no longer accepts.

Two cases. A developer key is rotated by revoking it and minting a new one. A deployment key is
rotated with a staged key and a commit, so that a running workload never loses a valid key:

```
 Deployer                                    Platform                         Workload (old key K1)
      │ POST …/stages/prod/credentials             │                                  │
      │   { "replaces": "cred_K1", "ttl": "P90D" } │                                  │
      │───────────────────────────────────────────▶│ K2 minted, state=staged          │
      │◀──── 201 K2 (valid on L3 now) ─────────────│ K1 still live                    │
      │ write K2 to secret store, redeploy          │                                  │
      │──────────────────────────────────────────────────────────────────────────────▶│ restarts on K2
      │ deploy succeeded?                           │                                  │
      │   yes: POST …/credentials/cred_K2/commit    │                                  │
      │───────────────────────────────────────────▶│ K2 live; K1 revoked after the     │
      │                                            │ stage's keyOverlap (default 0)    │
      │   no:  do nothing. K1 keeps working; K2 expires unused or is revoked later.    │
```

A platform that writes keys into a secret store on the workload's behalf (§8.13) rotates on its own
schedule and needs no deployer.

---

## 5. Common Rules

### 5.1 Transport

All surfaces MUST be served over HTTPS, except when the platform URL's host is a loopback address
(`localhost`, `127.0.0.0/8`, `::1`), where `http` MAY be used. Clients MUST refuse `http` for any
other host.

### 5.2 Same-origin rule

The control-plane base, the data-plane bases, the token-exchange endpoint and any brokered sign-in
endpoints MUST be same-origin with the platform URL. A platform whose components run on other hosts
MUST reverse-proxy these paths from its platform URL. Routing to different backends per application
or business unit is done **by credential, not by path**.

### 5.3 Versioning and extensibility

- The contract identifier is `ai-platform/1`. A change that alters the meaning of an existing member
  requires a new major version. Clients MUST refuse a discovery document whose contract major they
  do not implement.
- Receivers MUST ignore unknown JSON members.
- Requests to L2 MAY carry implementation-specific data in an `extensions` object whose member names
  are namespaced with a reverse-DNS or dotted prefix (`"tangkraft.costCentre"`). A platform MUST NOT
  require an extension member to grant a request that would otherwise be granted.

### 5.4 Identifiers

Project ids, app ids and stage names MUST match `^[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?$`. Model roles
and platform-model names MUST match `^[a-z0-9][a-z0-9._-]*(@[0-9]{4}-[0-9]{2})?$`; the optional
`@yyyy-mm` suffix denotes a pinned platform model.

### 5.5 Control-plane errors (RFC 9457)

Every L2 error response, and every error from the platform's own `/oauth/token` other than the
OAuth errors that RFC 6749 §5.2, RFC 8628 §3.5 and RFC 8693 §2.2.2 define, MUST use
`application/problem+json` [RFC9457] with the extension member `code`:

```json
{
  "type": "https://aip.example/ns/problem/registration_pending",
  "title": "Registration pending approval",
  "status": 403,
  "detail": "kundeservice/support-assistant at stage prod is waiting for approval.",
  "instance": "/api/v1/projects/kundeservice/apps/support-assistant/stages/prod",
  "code": "registration_pending",
  "approvalUrl": "https://home.tangkraft.test/approvals/rev_01JF…"
}
```

| Member | Type | Required | Meaning |
| --- | --- | --- | --- |
| `type` | URI | yes | `https://aip.example/ns/problem/{code}` for codes in the registry (§19.3) |
| `title` | string | yes | Short human summary |
| `status` | integer | yes | The HTTP status |
| `detail` | string | no | Human explanation for this occurrence |
| `instance` | URI reference | no | The request path |
| `code` | string | yes | Machine code from §19.3; clients switch on `code`, never on `title` |
| `reasons` | array of `{code, message}` | no | Further reasons, as in a grant |
| `approvalUrl` | URI | no | Where an operator approves, when relevant |
| `login` | string | no | A human hint for how to sign in (for example a CLI command) |

### 5.6 Authentication on L2

L2 requests carry `Authorization: Bearer <token>` [RFC6750]. A platform MUST accept exactly two
kinds of bearer token on L2:

1. an access token from the identity provider named by `auth.issuer`, whose audience is
   `auth.audience`; and
2. when token exchange is offered, a token the platform issued itself (`iss` equal to
   `auth.tokenExchange.issuer`), validated against its own published keys.

Workload tokens and keys MUST NOT be accepted on L2. The application is never an L2 caller.

---

## 6. Discovery (L0)

### 6.1 Request

```
GET /.well-known/ai-platform HTTP/1.1
Host: ai.tangkraft.test
Accept: application/json
```

The endpoint MUST be anonymous. It SHOULD send `Cache-Control: max-age=300`, and MAY send an
`ETag`. It MUST be served at the platform URL's origin; a redirect to another origin MUST NOT be
followed by clients.

### 6.2 Response

```json
{
  "contract": "ai-platform/1",
  "conformance": "platform",
  "platform": {
    "id": "https://ai.tangkraft.test",
    "name": "Tangkraft AI",
    "operator": "Tangkraft IT",
    "instance": "prod",
    "implementation": "tangkraft-gateway/0.1",
    "portal": "https://home.tangkraft.test"
  },
  "auth": {
    "issuer": "https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0",
    "brokered": true,
    "deviceAuthorizationEndpoint": "https://ai.tangkraft.test/oauth/device/code",
    "tokenEndpoint": "https://ai.tangkraft.test/oauth/token",
    "clientId": "7c1e0000-0000-4000-8000-0000000000c1",
    "audience": "api://ai.tangkraft.test/ai",
    "resource": "https://ai.tangkraft.test",
    "scopes": {
      "develop": "api://ai.tangkraft.test/ai/ai.develop",
      "deploy":  "api://ai.tangkraft.test/ai/ai.deploy",
      "admin":   "api://ai.tangkraft.test/ai/ai.admin"
    },
    "tokenExchange": {
      "endpoint": "https://ai.tangkraft.test/oauth/token",
      "subjectIssuers": [
        "https://token.actions.githubusercontent.com",
        "https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0"
      ],
      "subjectAudience": "api://ai.tangkraft.test/ai",
      "issuer": "https://ai.tangkraft.test",
      "jwksUri": "https://ai.tangkraft.test/oauth/jwks",
      "tokenTtl": "PT15M",
      "keyExchange": true
    },
    "cli": { "name": "tkai", "login": "tkai login https://ai.tangkraft.test" }
  },
  "controlPlane": {
    "url": "https://ai.tangkraft.test/api/v1",
    "auth": "bearer",
    "selfServiceProjects": false,
    "stages": {
      "dev":  { "developerKeys": true,  "developerKeyTtl": "PT12H", "approval": "none" },
      "test": { "developerKeys": false, "approval": "none" },
      "prod": { "developerKeys": false, "approval": "required", "keyOverlap": "PT0S" }
    }
  },
  "inference": {
    "openai":    { "baseUrl": "https://ai.tangkraft.test/openai/v1" },
    "anthropic": { "baseUrl": "https://ai.tangkraft.test/anthropic" },
    "mcp": null
  },
  "credentials": {
    "keyPrefix": "aip_",
    "keyHeaders": ["authorization", "x-api-key", "api-key", "ocp-apim-subscription-key"],
    "workload": {
      "audience": "api://ai.tangkraft.test/ai",
      "trustedIssuers": ["https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0"]
    },
    "vaultWriter": {
      "issuer": "https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0",
      "principalId": "7c1e0000-0000-4000-8000-0000000000e1"
    }
  },
  "models": {
    "catalog": "https://ai.tangkraft.test/api/v1/models",
    "catalogEtag": "\"c-2026-12-07-3\"",
    "wellKnownRoles": ["chat", "chat-small", "reasoning", "code", "embed"],
    "protocols": ["openai.chat", "openai.responses", "openai.embeddings", "anthropic.messages"]
  },
  "dataBoundary": {
    "max": ["EU"],
    "dataPlane": ["SE"],
    "dataPlaneAttestation": "discovered",
    "servedGeographyHeader": "ai-platform-geography"
  },
  "callerContext": { "headerPrefix": "ai-platform-" }
}
```

### 6.3 Members

| Member | Type | Required at | Meaning |
| --- | --- | --- | --- |
| `contract` | string | all | `ai-platform/1` |
| `conformance` | string | all | `inference`, `platform-lite` or `platform` (§16) |
| `platform.id` | string | all | Canonical origin; see §6.4 rule 1 |
| `platform.name`, `platform.operator` | string | all | Display |
| `platform.instance` | string | all | What this deployment is: `prod`, `test`, `dev`, `twin` or `replay`. Informational |
| `platform.implementation` | string | no | Informational. Clients MUST NOT change behaviour based on it |
| `platform.portal` | URI | no | Human portal. It MAY live on another origin than the platform (for example `https://home.tangkraft.test` beside the platform at `https://ai.tangkraft.test`); it is a link for people, and the same-origin rule (§5.2) does not apply to it |
| `auth` | object or null | platform | Null at `platform-lite` and `inference` |
| `auth.issuer` | URI | platform | The identity provider's issuer identifier |
| `auth.brokered` | boolean | platform | `true` when the platform runs the device flow itself (§7.2) |
| `auth.deviceAuthorizationEndpoint`, `auth.tokenEndpoint` | URI | when `brokered` | Brokered endpoints. MUST be same-origin |
| `auth.clientId` | string | platform | Public OAuth client for developer and deployer tools |
| `auth.audience` | string | platform | Audience of L2 access tokens and of workload tokens |
| `auth.resource` | URI | platform | Resource indicator [RFC8707]; MUST equal `platform.id` |
| `auth.scopes.develop`, `.deploy`, `.admin` | string | platform | Scope values for the three access levels (§7.5) |
| `auth.tokenExchange` | object | no | Present when the platform accepts RFC 8693 exchange (§7.3) |
| `auth.tokenExchange.endpoint` | URI | with `tokenExchange` | MUST be `{platform}/oauth/token` |
| `auth.tokenExchange.subjectIssuers` | array of URI | with `tokenExchange` | Issuers whose tokens may be presented as `subject_token` |
| `auth.tokenExchange.subjectAudience` | string | with `tokenExchange` | Required `aud` of a subject token |
| `auth.tokenExchange.issuer`, `.jwksUri`, `.tokenTtl` | | with `tokenExchange` | The platform's own tokens: issuer, signing keys [RFC7517], lifetime |
| `auth.tokenExchange.keyExchange` | boolean | no | Whether a workload token may be exchanged for a short-lived key (§7.4) |
| `auth.cli` | object | no | `{name, login}`: a human hint shown in errors |
| `controlPlane` | object or null | platform-lite, platform | Null at `inference` |
| `controlPlane.url` | URI | | MUST be `{platform}/api/v1` |
| `controlPlane.auth` | string | | `bearer`, or `none` at `platform-lite` |
| `controlPlane.selfServiceProjects` | boolean | | Whether any signed-in member may create projects |
| `controlPlane.stages.{s}` | object | | One entry per stage the platform serves (§11) |
| `inference.openai.baseUrl`, `inference.anthropic.baseUrl` | URI | all | Echo of the fixed paths (§9.1). Clients MAY derive them without discovery |
| `inference.mcp` | object or null | no | Reserved for an MCP surface; not specified here |
| `credentials.keyPrefix` | string or null | all | Prefix of platform keys; null when keys carry no prefix |
| `credentials.keyHeaders` | array | all | Lower-case header names accepted on L3 (§9.2) |
| `credentials.workload` | object or null | no | Audience and issuers for workload tokens on L3 |
| `credentials.vaultWriter` | object or null | no | The principal the platform uses to write keys into a workload's secret store (§8.13). The name is historical; the store need not be a key vault |
| `models.catalog` | URI | platform-lite, platform | L2 catalogue (§8.3) |
| `models.catalogEtag` | string | no | Current catalogue entity tag |
| `models.wellKnownRoles` | array | platform-lite, platform | Model roles every project resolves by default |
| `models.protocols` | array | all | Protocol identifiers served (§19.5) |
| `dataBoundary.max` | array | all | The widest boundary any registration can be granted |
| `dataBoundary.dataPlane`, `.dataPlaneAttestation` | | all | Where the platform's own data plane runs (§12.4) |
| `dataBoundary.servedGeographyHeader` | string | all | Response header carrying served geography (§9.6) |
| `callerContext.headerPrefix` | string | all | Prefix of caller-context headers (§9.5) |

### 6.4 Origin rules

Discovery is fetched anonymously from a URL that configuration can change (a file in a cloned
repository, an environment variable, a typo). Nothing in it is trusted beyond its origin. A client:

1. MUST refuse a document whose `platform.id` is not the canonical form of the origin it fetched.
2. MUST key every cache of tokens and keys on that fetched origin, never on a value the document
   states. A spoofed document therefore cannot pick up a cached login for another platform.
3. MUST refuse a document in which `controlPlane.url`, an inference base, a brokered endpoint or
   `auth.tokenExchange.endpoint` is not same-origin with the platform URL.
4. When `auth.brokered` is false or absent, MUST obtain the device-authorization and token
   endpoints from the issuer's own metadata, `{auth.issuer}/.well-known/openid-configuration`
   [OIDC.Discovery] or the RFC 8414 equivalent [RFC8414], and MUST ignore any such endpoints in the
   discovery document.
5. MUST send the RFC 8707 `resource` parameter equal to the platform id on every token request. The
   platform MUST reject on L2 a token whose resource or audience is not its own.
6. SHOULD pin `auth.audience` and `auth.issuer` per platform id on first successful sign-in, and
   SHOULD treat a later change as an error that a person must confirm, not as a reason to sign in
   again silently.
7. SHOULD, when the platform URL came from a file inside a source repository rather than from the
   user's own configuration, show the URL and ask for confirmation before the first sign-in against
   it.

A twin at `http://localhost:7300` is a distinct platform id and never shares a cache with
production.

**Choosing host names (informative).** The protocol does not prescribe host names; the platform URL
is always configured, never guessed. The examples use `ai.tangkraft.test` for the platform and
`home.tangkraft.test` for the portal. A short name that states its purpose works well for the
platform URL, because developers type it once and it then lives in repositories, pipelines and
environment variables for years. Since the platform id has no path and the protocol paths sit at the
root of the origin, the platform normally gets a host of its own rather than a path on a shared API
host; a dedicated host also lets it carry its own firewall and API-management policy for long,
streamed requests. One name with separate public and private DNS views keeps the audience and every
client cache the same inside and outside the network. The portal is a client like any other: it may
sit beside the platform on a sibling host, under a path of the platform origin, or inside a
developer portal the organisation already runs, and the platform links to it from
`platform.portal`. Sibling hosts share one site for cookie purposes, so the platform authenticates
control-plane and data-plane requests by the credentials in the request headers (§5.6, §9.2), never
by cookie.

---

## 7. Sign-in for People and Pipelines (L1)

### 7.1 People: device authorization grant

Developers, and people deploying from their own machine, sign in with the OAuth 2.0 Device
Authorization Grant [RFC8628]. All parameter, response and error names are exactly those of
RFC 8628 §3.1–§3.5. The client:

- uses `auth.clientId` as `client_id`;
- requests the scope it needs: `auth.scopes.develop` by default, `auth.scopes.deploy` only for a
  deploy;
- includes `resource={platform id}` [RFC8707];
- shows `user_code` and `verification_uri` (or `verification_uri_complete`) to the person, and
  polls the token endpoint honouring `interval` and `slow_down`.

A client MUST NOT start a device flow when it is not interactive (no terminal, a CI system, or an
explicit non-interactive flag). It MUST instead fail with an error naming how to sign in (the
`auth.cli.login` hint, when present).

### 7.2 Brokered sign-in

When the identity provider offers no device authorization endpoint, the platform MAY act as a
**broker**. It then:

- issues device codes itself at `auth.deviceAuthorizationEndpoint`;
- serves a verification page at its own origin and runs the authorization code grant with PKCE
  [RFC7636] against the identity provider, server side;
- returns the identity provider's tokens from `auth.tokenEndpoint` when polled.

A client MUST NOT be able to tell a brokered sign-in from a direct one, apart from
`auth.brokered`. Tokens obtained through the broker are the identity provider's own; the platform
MUST NOT mint L2 tokens for people through the broker.

### 7.3 Pipelines: token exchange

A deployer in a CI system with its own OIDC issuer obtains a platform token by OAuth 2.0 Token
Exchange [RFC8693] at `auth.tokenExchange.endpoint`. No stored secret is involved.

**Request** (form-encoded, as RFC 8693 §2.1):

| Parameter | Value |
| --- | --- |
| `grant_type` | `urn:ietf:params:oauth:grant-type:token-exchange` |
| `subject_token` | the CI system's OIDC token, requested with audience `auth.tokenExchange.subjectAudience` |
| `subject_token_type` | `urn:ietf:params:oauth:token-type:jwt` |
| `requested_token_type` | `urn:ietf:params:oauth:token-type:access_token` |
| `resource` | the platform id |
| `scope` | `auth.scopes.deploy` |
| `ai_project` | the project id |
| `ai_stage` | the stage |

```
POST /oauth/token HTTP/1.1
Host: ai.tangkraft.test
Content-Type: application/x-www-form-urlencoded

grant_type=urn%3Aietf%3Aparams%3Aoauth%3Agrant-type%3Atoken-exchange
&subject_token=eyJhbGciOiJSUzI1NiIs…
&subject_token_type=urn%3Aietf%3Aparams%3Aoauth%3Atoken-type%3Ajwt
&requested_token_type=urn%3Aietf%3Aparams%3Aoauth%3Atoken-type%3Aaccess_token
&resource=https%3A%2F%2Fai.tangkraft.test
&scope=api%3A%2F%2Fai.tangkraft.test%2Fai%2Fai.deploy
&ai_project=kundeservice
&ai_stage=prod
```

**Processing.** The platform MUST:

1. validate the subject token: signature against its issuer's published keys, `iss` in
   `subjectIssuers`, `aud` equal to `subjectAudience`, not expired;
2. find a deployer binding in `ai_project` whose issuer equals `iss` and whose subject matches
   `sub` (§8.11), and whose stages include `ai_stage`; otherwise answer `invalid_grant`
   (RFC 6749 §5.2) with an `error_description` beginning `deployer_not_bound`;
3. issue a JWT with `iss` = `auth.tokenExchange.issuer`, `aud` = `auth.audience`, a lifetime no
   longer than `tokenTtl`, the scope `deploy`, and the claims below.

| Claim | Meaning |
| --- | --- |
| `sub` | The subject token's `sub` |
| `ai_subject_iss` | The subject token's `iss` |
| `ai_project` | The project the binding was found in |
| `ai_stage` | The single stage this token may act on |
| `scope` | `ai.deploy` |

**Response** (RFC 8693 §2.2.1):

```json
{
  "access_token": "eyJhbGciOiJFUzI1NiIsImtpZCI6InAtMjAyNi0xMiJ9…",
  "issued_token_type": "urn:ietf:params:oauth:token-type:access_token",
  "token_type": "Bearer",
  "expires_in": 900,
  "scope": "ai.deploy"
}
```

L2 MUST refuse an exchanged token on any stage or project other than the one it names, with
`403 stage_mismatch`. Trusting an issuer only makes its tokens *validatable*; it grants nothing
without a deployer binding.

Identity providers generally do not perform this exchange for third-party CI tokens; the platform
is the token issuer here, not the identity provider.

### 7.4 Workloads: exchanging a workload token for a key (OPTIONAL)

Some SDKs read a static key once and cannot refresh a JWT. When `auth.tokenExchange.keyExchange`
is true, a workload MAY exchange its workload token for a short-lived key:

| Parameter | Value |
| --- | --- |
| `grant_type` | `urn:ietf:params:oauth:grant-type:token-exchange` |
| `subject_token` | the workload token (audience `credentials.workload.audience`) |
| `subject_token_type` | `urn:ietf:params:oauth:token-type:jwt` |
| `requested_token_type` | `https://aip.example/ns/token-type/key` |
| `resource` | the platform id |

The platform validates the token against `credentials.workload.trustedIssuers`, finds the workload
binding (§8.12), and returns a key for that registration with `issued_token_type` equal to the
requested type, `token_type` `Bearer`, and `expires_in` of minutes. The key is an ordinary L3 key
and is subject to the kill switch.

### 7.5 Scopes

| Scope | Grants | Requested by | Refresh token on a developer machine |
| --- | --- | --- | --- |
| `develop` | `/me`, catalogue, projects (read); register and obtain developer keys at stages with `developerKeys: true` | developer tools by default | allowed |
| `deploy` | register, mint deployment keys, bind workloads and secret targets at any stage, **only through a matching deployer binding** | deploying clients | SHOULD NOT be stored |
| `admin` | create projects (unless self-service), approve, suspend, resume, manage deployer bindings, transfer app ownership | the portal or a dedicated admin client, with step-up authentication | MUST NOT be stored |

A tool that starts applications for a developer MUST request only `develop`. No credential held on
a developer's machine for day-to-day work can approve, suspend or rebind deployers.

### 7.6 Caller precedence (informative)

A client that may run in several contexts SHOULD look for a caller token in this order and use the
first found: an explicitly supplied access token; a CI OIDC token it can exchange (§7.3); a cached
develop-scope login, refreshed silently; an interactive device flow, if interactive; otherwise fail
with the sign-in hint. It never prompts in CI.

---
## 8. Control Plane (L2)

### 8.1 Overview

Base: `{cp}` = `controlPlane.url` = `{platform}/api/v1`. Request and response bodies are
`application/json`, camelCase. Errors follow §5.5. The caller is always a person or a pipeline
(§5.6), never an application.

| # | Method | Path | Scope | Purpose |
| --- | --- | --- | --- | --- |
| 8.2 | GET | `/me` | develop | Who is signed in; projects they may register into |
| 8.3 | GET | `/models` | develop | Platform-model catalogue |
| 8.4 | GET | `/projects` | develop | Projects visible to the caller |
| 8.4 | GET | `/projects/{p}` | develop | One project: tier, effective policy, members, model-role mapping |
| 8.5 | POST | `/projects` | admin, or develop when self-service | Create a project |
| 8.6 | PUT | `/projects/{p}/apps/{a}` | develop (dev) or deploy | Upsert the app record |
| 8.7 | PUT | `/projects/{p}/apps/{a}/stages/{s}` | develop (dev) or deploy | Upsert the request; receive the grant |
| 8.7 | GET | `/projects/{p}/apps/{a}/stages/{s}` | develop or deploy | Current grant |
| 8.8 | POST | `/projects/{p}/apps/{a}/stages/{s}/credentials` | develop (dev) or deploy | Mint a key |
| 8.8 | GET | `/projects/{p}/apps/{a}/stages/{s}/credentials` | owner, admin | List keys (masked) |
| 8.8 | GET | `/projects/{p}/apps/{a}/stages/{s}/credentials/{id}` | owner, admin | One key (masked) |
| 8.8 | DELETE | `/projects/{p}/apps/{a}/stages/{s}/credentials/{id}` | owner, admin | Revoke a key |
| 8.9 | POST | `/projects/{p}/apps/{a}/stages/{s}/credentials/{id}/commit` | deploy | Make a staged key live; revoke the key it replaces |
| 8.10 | POST | `/projects/{p}/apps/{a}/stages/{s}/approve` | admin | Approve the pending request or revision |
| 8.10 | POST | `/projects/{p}/apps/{a}/stages/{s}/suspend` | admin | Kill switch |
| 8.10 | POST | `/projects/{p}/apps/{a}/stages/{s}/resume` | admin | Lift a suspension |
| 8.11 | GET, PUT | `/projects/{p}/deployers` | admin (caller is a project owner or platform admin); GET also develop for owners | Deployer bindings |
| 8.12 | PUT | `/projects/{p}/apps/{a}/stages/{s}/workloads/{id}` | deploy | Bind a workload identity |
| 8.12 | DELETE | `/projects/{p}/apps/{a}/stages/{s}/workloads/{id}` | deploy, admin | Remove a workload binding |
| 8.13 | PUT | `/projects/{p}/apps/{a}/stages/{s}/vault-target` | deploy | Ask the platform to write and rotate the key into a secret store (OPTIONAL) |
| 14.2 | GET | `/usage` | develop (own), admin | Token usage |

"Owner" means the person or deployer binding that owns the app record (§8.6), or a project owner.

Response bodies are kept to the smallest shape that serves the flows in §4.

List endpoints in this version return complete lists; there is no pagination except on `/usage`
(§14.2).

### 8.2 GET /me

```json
{
  "subject": "3f2b…",
  "issuer": "https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0",
  "name": "Mikkel Lund",
  "username": "mikkel.lund@tangkraft.test",
  "kind": "person",
  "scopes": ["develop"],
  "projects": [
    { "id": "kundeservice", "displayName": "Kundeservice", "membership": "member" },
    { "id": "udvikling",    "displayName": "Udvikling",    "membership": "owner" }
  ]
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `subject`, `issuer` | string | The caller's identity as validated |
| `name`, `username` | string | Display; absent for pipelines |
| `kind` | string | `person` or `pipeline` |
| `scopes` | array | `develop`, `deploy`, `admin` held by this token |
| `projects[]` | array | Projects the caller may register into, with `membership` `owner` or `member` |
| `stage` | string | Present for an exchanged token: the one stage it may act on |

### 8.3 GET /models

The catalogue of platform models. The platform SHOULD send an `ETag` equal to
`models.catalogEtag` and MUST honour `If-None-Match` with `304 Not Modified`.

```json
{
  "etag": "\"c-2026-12-07-3\"",
  "models": [
    { "id": "chat-eu", "family": "gpt-5-mini", "kinds": ["chat"],
      "protocols": ["openai.chat", "openai.responses"],
      "geography": ["SE"], "attestation": "discovered",
      "pins": ["chat-eu@2026-12"], "deprecatedAfter": null },
    { "id": "code-eu", "family": "glm-5.3", "kinds": ["chat"],
      "protocols": ["openai.chat", "anthropic.messages"],
      "geography": ["DE"], "attestation": "declared", "pins": [], "deprecatedAfter": null },
    { "id": "embed-eu", "family": "text-embedding", "kinds": ["embedding"],
      "protocols": ["openai.embeddings"],
      "geography": ["DE"], "attestation": "declared", "pins": [], "deprecatedAfter": "2027-06-30" }
  ]
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `id` | string | Platform-model name |
| `family` | string | Informative family hint used for `prefer` (§10.2). Not an upstream identifier |
| `kinds` | array | `chat`, `embedding`, … (§19.6) |
| `protocols` | array | Protocol identifiers (§19.5) the model can be reached over |
| `geography` | array | Where requests to this model are processed (§12) |
| `attestation` | string | §12.2 |
| `pins` | array | Pinned names that currently resolve to the same upstream |
| `deprecatedAfter` | date or null | After this date the model MAY be withdrawn |

### 8.4 GET /projects, GET /projects/{p}

`GET /projects` returns `{"projects": [ <project summary> … ]}` with `id`, `displayName`, `tier`.
`GET /projects/{p}` returns the full object:

```json
{
  "id": "kundeservice",
  "displayName": "Kundeservice",
  "tier": "standard",
  "policy": {
    "limits": { "tokensPerMinute": 15000, "tokensPerMonth": 10000000 },
    "dataBoundary": ["EU"],
    "attestationFloor": "declared",
    "recording": { "allowed": false, "stages": [] },
    "approval": { "prod": "required" }
  },
  "roleMapping": { "chat": "chat-eu", "embed": "embed-eu" },
  "members": [
    { "username": "mikkel.lund@tangkraft.test", "membership": "member" }
  ],
  "apps": ["support-assistant", "ticket-worker"]
}
```

`policy` is the *effective* policy derived from the tier and any project overrides; tiers
themselves are not managed through this protocol. `roleMapping` MAY carry per-stage maps as
`{"chat": {"dev": "chat-small-eu", "prod": "chat-eu"}}`. `404 not_found` when the project does not
exist or is not visible to the caller (the two cases MUST be indistinguishable).

### 8.5 POST /projects

Allowed for `admin`, or for any `develop` caller when `selfServiceProjects` is true; otherwise
`403 scope_required`.

```json
{ "id": "udvikling", "displayName": "Udvikling", "tier": "experiment" }
```

`201 Created` with the project object and `Location`. `409 conflict` if the id exists. Platforms
MAY also create projects out of band (portal, seed configuration). A seed MUST be create-if-missing:
re-applying configuration never overwrites state changed at runtime.

### 8.6 PUT /projects/{p}/apps/{a}

Upserts the app record.

```json
{
  "displayName": "Support assistant",
  "source": {
    "repo": "https://git.tangkraft.test/kundeservice",
    "component": "support-assistant"
  }
}
```

`201` on create, `200` on update. Rules:

- The caller MUST be a project member (`403 not_a_member`), or hold a deploy token bound to the
  project.
- **App ownership.** On a stage other than `dev`, the app record belongs to the deployer binding
  that first registered it. A request from another binding in the same project MUST be refused with
  `403 app_owned_elsewhere` until the owner transfers it. One pipeline cannot take over another
  app's grant by naming its id. This version defines no transfer endpoint (Appendix A, issue 14).
- There is no default project. A client MUST NOT invent a project from its own name.

`source` is free-form provenance. Its members are informational.

### 8.7 PUT and GET /projects/{p}/apps/{a}/stages/{s}: the request and the grant

The central exchange. `PUT` is declarative and idempotent: it states the complete request, and the
response is the resulting grant.

**Request:**

```json
{
  "roles": [
    { "name": "chat",  "kind": "chat", "protocols": ["openai.responses"], "prefer": ["gpt-5-mini"] },
    { "name": "embed", "kind": "embedding" }
  ],
  "dataBoundary": ["EU"],
  "requestedLimits": { "tokensPerMinute": 20000 },
  "recording": false,
  "context": { "projectName": "Kundeservice" },
  "source": { "repo": "https://git.tangkraft.test/kundeservice", "component": "support-assistant" },
  "extensions": {}
}
```

| Member | Type | Required | Meaning |
| --- | --- | --- | --- |
| `roles[]` | array | yes | Model roles the app will use |
| `roles[].name` | string | yes | The model role (§5.4) |
| `roles[].kind` | string | no | `chat` (default), `embedding`, … |
| `roles[].protocols` | array | no | Protocols the resolved model MUST speak. A requirement, not a restriction: the app may still call other protocols the model speaks |
| `roles[].prefer` | array | no | Family hints (§10.2) |
| `roles[].boundary` | array | no | Per-model-role tightening of `dataBoundary` |
| `dataBoundary` | array | no | Hard requirement: only models whose geography is within it may be granted |
| `minimumAttestation` | string | no | Attestation floor for this app (§12.2); can only raise the project's floor |
| `requestedLimits` | object | no | Self-limits `tokensPerMinute`, `tokensPerMonth`, `requestsPerMinute`. Enforced as the minimum of request and policy; never raises policy |
| `recording` | boolean | no | `true` only for a recording client (§13). Default `false` |
| `context` | object | no | String key/value pairs bound to every credential of this registration and sent upstream (§9.5) |
| `source` | object | no | Provenance |
| `extensions` | object | no | Namespaced extras (§5.3) |

**Response (the grant):**

```json
{
  "project": "kundeservice",
  "app": "support-assistant",
  "stage": "prod",
  "status": "active",
  "approvalUrl": null,
  "reasons": [
    { "code": "limits.capped", "message": "tokensPerMinute capped at 15000 by tier 'standard'" }
  ],
  "roles": {
    "chat":  { "model": "chat-eu",  "geography": ["SE"], "attestation": "discovered",
               "protocols": ["openai.chat", "openai.responses"] },
    "embed": { "model": "embed-eu", "geography": ["DE"], "attestation": "declared",
               "protocols": ["openai.embeddings"] }
  },
  "limits": { "tokensPerMinute": 15000, "tokensPerMonth": 10000000 },
  "credentialKinds": ["key", "workload"],
  "pendingRevision": null,
  "suspended": false,
  "inference": {
    "openai": "https://ai.tangkraft.test/openai/v1",
    "anthropic": "https://ai.tangkraft.test/anthropic"
  }
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `project`, `app`, `stage` | string | The registration this grant belongs to |
| `status` | string | `active`, `pending` or `denied` |
| `approvalUrl` | URI or null | Where an operator approves, when `pending` |
| `reasons[]` | array | Every cap, denial and notable decision, with a code from §19.7 |
| `roles.{name}` | object | Resolved platform model, its geography, attestation and protocols |
| `limits` | object | What is enforced |
| `credentialKinds` | array | `key`, `workload` |
| `pendingRevision` | object or null | A widening request awaiting approval (below) |
| `suspended` | boolean | Kill switch state (§8.10) |
| `inference` | object | Echo of the fixed paths. Informational |

**Status codes:**

| Status | When |
| --- | --- |
| `200 OK` | Grant `active` with no pending revision, or `denied` |
| `202 Accepted` | Grant `pending`, or `active` with a `pendingRevision`. The platform SHOULD send `Retry-After` |
| `403` | `not_a_member`, `app_owned_elsewhere`, `deployer_not_bound`, `stage_mismatch`, `recording_not_allowed`, `scope_required` |
| `404 unknown_stage` | The stage is not listed in discovery |
| `422 invalid_request` | The body is malformed or an identifier is invalid |

**Grant rules.** The platform MUST apply these:

1. A requirement that cannot be met is a **denial with a reason, never a silent downgrade**: for
   example an EU boundary on a model role that only a global model serves, or
   `anthropic.messages` on a model role whose model does not speak it.
2. A requested limit above policy is **capped, with a reason**, not denied.
3. Credentials of a `pending` registration MAY be minted but MUST be refused on L3 with
   `403 registration_pending` until approval. This holds for keys, workload bindings and secret
   targets alike.
4. **Widening re-enters approval.** On a stage that requires approval and already has an approved
   grant, a request that widens it (a new model role, a wider boundary, higher limits, or
   `recording: true`) MUST NOT take effect. The platform keeps serving the approved grant
   (`status: "active"`) and records a pending revision, returned as
   `pendingRevision: {"id", "requested", "approvalUrl", "reasons"}`, with `202 Accepted`.
   Narrowing takes effect at once.
5. A move of a model role to another platform model by the operator is a grant change. It MUST be
   logged and MAY require approval on stages that require approval.

**Polling.** A client waiting for approval polls `GET` on the same path. It SHOULD honour
`Retry-After`, and in its absence SHOULD wait at least 15 seconds between polls. A deployer
(§4.3) chooses one of three behaviours while pending, and SHOULD make the choice explicit:

| Behaviour | Effect |
| --- | --- |
| `fail` (RECOMMENDED default) | Stop the deploy and report `approvalUrl`; rerun after approval |
| `wait` | Poll until `active`, `denied` or a timeout |
| `continue` | Deploy with inert credentials; the workload sees `registration_pending` until approval |

`GET` returns the same object and `200`, whatever the status.

### 8.8 Credentials

#### 8.8.1 POST …/stages/{s}/credentials: mint

```json
{ "ttl": "P90D", "label": "deploy 2026-12-07", "replaces": "cred_01JEZ3…" }
```

| Member | Type | Required | Meaning |
| --- | --- | --- | --- |
| `ttl` | duration | no | Requested lifetime. The platform MAY shorten it; for developer keys it is the stage's `developerKeyTtl` |
| `label` | string | no | Free text shown in listings |
| `replaces` | string | no | Id of the key this one replaces on commit (§8.9). Only for deployment keys |
| `holder` | string | no | Ignored if it agrees with the derived holder; `422 holder_mismatch` if it contradicts it |

**Response** `201 Created`:

```json
{
  "id": "cred_01JF0Q…",
  "key": "aip_k7Lw2…",
  "holder": "workload",
  "developer": null,
  "state": "staged",
  "createdAt": "2026-12-07T10:02:11Z",
  "expiresAt": "2027-03-07T10:02:11Z"
}
```

Rules:

- The **holder is derived from the caller**, never chosen by it. A person with a develop token at a
  stage with `developerKeys: true` receives a developer key (`holder: "developer"`, `developer`
  set to the person's username). A deployer receives a deployment key (`holder: "workload"`).
- A person with only a develop token at a stage without `developerKeys` gets `403 stage_mismatch`.
  Developer keys never work on `test` or `prod`, and deployment keys never carry a person.
- The `key` value is returned **once**. The platform MUST store only a hash.
- `state` is `staged` for a deployment key and `live` for a developer key. A staged key is valid on
  L3 at once (subject to approval); the commit marks it live and revokes the key it `replaces`, if
  any. A deployer never revokes a running workload's key before its own deploy succeeded.
- Keys SHOULD start with `credentials.keyPrefix`, and MUST NOT be three base64url segments separated
  by dots, so they can never be confused with a JWT (§9.2).

**Client reuse (RECOMMENDED).** A developer tool SHOULD cache a developer key per
`(platform id, project, app)` and reuse it across restarts until less than one third of its
lifetime is left (4 h of 12 h). A deploying client SHOULD reuse a valid deployment key that is
already in the target's secret store and mint a replacement only when it nears expiry or on request.

#### 8.8.2 GET …/credentials, GET …/credentials/{id}

```json
{
  "credentials": [
    { "id": "cred_01JF0Q…", "holder": "workload", "developer": null, "label": "deploy 2026-12-07",
      "state": "live", "masked": "aip_k7L…w2fQ",
      "createdAt": "2026-12-07T10:02:11Z", "expiresAt": "2027-03-07T10:02:11Z", "lastUsedAt": "2026-12-07T11:40:00Z" }
  ]
}
```

A developer sees only their own developer keys; an app owner sees deployment keys; an admin sees
all. `masked` MUST NOT reveal more than the prefix plus four characters at each end.

#### 8.8.3 DELETE …/credentials/{id}: revoke

`204 No Content`. Revocation MUST take effect on L3 within the bound in §8.10. Revoking a developer
key and minting a new one is how a developer rotates (§4.5).

### 8.9 POST …/credentials/{id}/commit

Called by a deployer after the deploy that installed key `{id}` succeeded. Body empty.

- The key's `state` becomes `live`.
- The key named in its `replaces`, if any, is revoked once the stage's `keyOverlap` has elapsed
  (default immediately).
- A deployer MUST NOT commit when the deploy failed. An uncommitted staged key remains valid until
  it expires or is revoked; the replaced key is untouched.
- Commit is idempotent: committing a `live` key returns `200` with no effect.

Response `200` with the credential object (masked).

**Deploying clients.** A deploying client MUST obtain the deployment credential (and, where the stage
requires approval, observe the grant according to its chosen pending behaviour, §8.7) **before** it
starts the workload with that credential. It MUST deliver the key to the target's secret store, not
to deployment state that may be cached or restored by other jobs; such state MAY hold the credential
id and expiry. If the platform is unreachable at deploy time, the client MAY leave a still-valid key
already in the target alone, and MUST NOT re-send a cached copy from local state.

### 8.10 Approve, suspend, resume

`POST …/stages/{s}/approve`, `…/suspend`, `…/resume`. Admin scope required (`403 scope_required`
otherwise).

```json
{ "reason": "Reviewed by Anders Berg, change ticket TK-4411", "revision": "rev_01JF…" }
```

`revision` is required for `approve` when a pending revision exists and identifies what is being
approved, so an admin never approves a request that changed after they looked at it
(`409 revision_changed` otherwise). Each returns `200` with the grant object.

**Kill switch.** `suspend` stops **every** credential of the registration (keys, exchanged keys,
workload tokens via their bindings, secret-store keys). The platform MUST check registration state
on every L3 request and MUST NOT serve a suspended registration more than **10 seconds** after the
suspend call returned; it SHOULD do so within 5 seconds. Removing a role assignment or group
membership at the identity provider is not revocation; suspension is.

### 8.11 Deployer bindings: GET and PUT /projects/{p}/deployers

`PUT` replaces the project's whole list.

```json
{
  "bindings": [
    { "issuer": "https://token.actions.githubusercontent.com",
      "subject": "repo:tangkraft/kundeservice:ref:refs/heads/main", "stages": ["test"] },
    { "issuer": "https://token.actions.githubusercontent.com",
      "subject": "repo:tangkraft/kundeservice:pull_request", "stages": ["test"] },
    { "issuer": "https://token.actions.githubusercontent.com",
      "subject": "repo:tangkraft/kundeservice:environment:prod", "stages": ["prod"] }
  ]
}
```

Rules:

- A `subject` MAY end in `*`, matching any suffix. A wildcard subject on a stage that requires
  approval MUST be refused with `422 deployer_subject_not_exact`, because it also matches jobs
  running untrusted code (pull requests).
- Pull-request subjects SHOULD be bound to `test` only.
- A person deploying from their own machine acts with their deploy-scoped token and needs a binding
  for their own `(issuer, subject)`; without one they get `403 deployer_not_bound`. Platforms
  SHOULD NOT bind people to stages that require approval.

`GET` returns the same shape. Response to `PUT`: `200` with the list.

### 8.12 Workload bindings: PUT and DELETE …/stages/{s}/workloads/{id}

Binds a workload identity, so that its workload tokens are accepted on L3 (and, when offered,
exchanged for keys). `{id}` is a client-chosen label.

```json
{
  "issuer": "https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0",
  "subject": "7c1e0000-0000-4000-8000-0000000000d2",
  "clientId": "7c1e0000-0000-4000-8000-0000000000d1",
  "proof": { "token": "eyJhbGciOiJSUzI1NiIs…", "tokenType": "urn:ietf:params:oauth:token-type:jwt" }
}
```

Rules:

- `issuer` MUST be in `credentials.workload.trustedIssuers`.
- `(issuer, subject)` maps to **at most one** registration per platform. A second binding is refused
  with `409 workload_bound_elsewhere`.
- Binding requires **proof of control**: a token issued to that principal, with
  `aud = credentials.workload.audience`, presented in `proof`. A platform MAY accept an
  out-of-band proof instead (for example, checking that a cloud identity created in the same deploy
  belongs to a subscription the project declared); such proofs are implementation-specific.
- `200` on success with the binding (without `proof`). `DELETE` returns `204`.

### 8.13 Secret-store target: PUT …/stages/{s}/vault-target (OPTIONAL)

For workloads whose runtime reads a key from a secret store but whose SDK cannot use workload
tokens, the deployer asks the platform to write the key into the store and rotate it there.

```json
{ "kind": "azure-key-vault", "uri": "https://kv-kundeservice.vault.tangkraft.test/", "secret": "support-assistant-ai-key",
  "rotateEvery": "P30D" }
```

- The deployer grants `credentials.vaultWriter` write access to **that one secret** before or
  after this call; how is store-specific.
- A `(store, secret)` pair is bound to exactly one registration. A second registration naming it
  gets `403 vault_target_taken`.
- The platform writes a key immediately (or when the registration becomes active), rotates it on
  schedule without redeploy, and revokes the previous key after `keyOverlap`.
- Response `200`: `{"state": "writing|written|pending|failed", "writer": {…}, "lastWrittenAt": …}`.
- `kind` values are listed in §19.8.

---
## 9. Data Plane (L3)

### 9.1 Fixed paths

The data plane lives at fixed paths below the platform URL. A client MAY derive them without
fetching discovery, which lets a deploying client produce a workload's complete configuration
offline.

| Surface | Base | Paths a platform MUST serve |
| --- | --- | --- |
| OpenAI-compatible | `{platform}/openai/v1` | `GET /models`; for each protocol it lists in `models.protocols`: `POST /chat/completions` (`openai.chat`), `POST /responses` (`openai.responses`), `POST /embeddings` (`openai.embeddings`) |
| Anthropic Messages | `{platform}/anthropic` | `POST /v1/messages`, `POST /v1/messages/count_tokens`, `GET /v1/models` (when `anthropic.messages` is listed) |
| MCP | `{platform}/mcp` | OPTIONAL; not specified in this version |

Request and response bodies, streaming (server-sent events) and headers are those of the OpenAI API
[OpenAI.API] and the Anthropic Messages API [Anthropic.Messages] respectively. The platform MUST pass
through `anthropic-version` and `anthropic-beta` request headers unchanged, and MUST NOT redirect any
of these paths. The classic Azure OpenAI routes (`/openai/deployments/{d}/…`) are not part of the
protocol.

A deployed workload that must reach the platform through a private address (inside a cluster,
through a private endpoint) MAY be configured with a different origin that serves the same paths;
this is deployment configuration and does not change the protocol.

### 9.2 Credentials on the data plane

A workload presents exactly one credential, in any header listed in `credentials.keyHeaders`:

| Header | Typical sender |
| --- | --- |
| `Authorization: Bearer <credential>` | OpenAI SDKs; Anthropic SDKs with an auth token |
| `x-api-key: <credential>` | Anthropic SDKs with an API key |
| `api-key: <credential>` | Azure SDKs |
| `Ocp-Apim-Subscription-Key: <credential>` | API-management conventions |

The platform classifies the value:

1. a value that begins with `credentials.keyPrefix` (or, when the prefix is null, any value the
   platform recognises as its key) is a **key**;
2. a value of three base64url segments separated by `.` is a **workload token**, validated against
   `credentials.workload.trustedIssuers` and `credentials.workload.audience`, and mapped to a
   registration through its workload binding;
3. anything else is `401 invalid_credential`.

If more than one credential header is present with *different* non-empty values, the platform MUST
use `Authorization` and ignore the others. The platform MUST strip every credential header before
calling an upstream.

### 9.3 GET {openai}/models

Answers with the **caller's grant**: one entry per granted model role and one per granted platform
model, in the OpenAI list shape.

```json
{
  "object": "list",
  "data": [
    { "id": "chat",     "object": "model", "created": 1765065600, "owned_by": "https://ai.tangkraft.test" },
    { "id": "embed",    "object": "model", "created": 1765065600, "owned_by": "https://ai.tangkraft.test" },
    { "id": "chat-eu",  "object": "model", "created": 1765065600, "owned_by": "https://ai.tangkraft.test" },
    { "id": "embed-eu", "object": "model", "created": 1765065600, "owned_by": "https://ai.tangkraft.test" }
  ]
}
```

`GET {anthropic}/v1/models` answers the same set in the Anthropic list shape (`data[]` of
`{type: "model", id, display_name, created_at}`, plus `has_more`, `first_id`, `last_id`), limited to
models reachable over `anthropic.messages`, and MUST honour the `limit` query parameter.

This standard call is how an application, or a developer with `curl`, sees what it may use.

### 9.4 Model resolution

The `model` field of every inference request is resolved against the caller's registration, first
match wins:

1. a model role in the grant resolves to its platform model;
2. a granted platform model (including a granted pin) passes through;
3. anything else is `403 model_not_allowed`.

The upstream model is then chosen by the platform. The response's `model` field SHOULD contain the
value the caller sent, so SDKs that compare it do not fail.

### 9.5 Caller context

For each request, the platform sends upstream (and to replay platforms) a set of caller-context
headers named `{callerContext.headerPrefix}{key}`:

- every key/value of the registration's `context` (§8.7);
- the reserved keys `project`, `app`, `stage`, and `developer` (developer keys only).

The platform sets reserved keys and **overrides** any value the application supplied for them.
Applications MAY send further `{prefix}{key}` headers for non-reserved keys; the platform MAY pass
them through. When the registration's `context` sets no `projectName`, it defaults to the project's
display name.

Context keys MUST match `^[A-Za-z][A-Za-z0-9]*$`. The header name is the prefix followed by the key
verbatim; header names are case-insensitive, so receivers MUST compare keys case-insensitively.

Tangkraft's platform advertises the prefix `ai-platform-`. Other platforms MAY advertise another
prefix; clients and replay platforms MUST read it from discovery.

### 9.6 Response headers

Every successful L3 response MUST carry:

| Header | Value |
| --- | --- |
| `{dataBoundary.servedGeographyHeader}` | Where this request was processed (§12.1), e.g. `SE`, `EU`, `local` |
| `{prefix}project`, `{prefix}app`, `{prefix}stage` | The registration that was charged |

These are for log correlation. The geography header is the platform's own claim, not independent
evidence (§12.3).

### 9.7 Limits

Limits are enforced per registration. When a limit is reached, the platform MUST answer
`429 token_limit_exceeded` with `Retry-After` (seconds). It SHOULD also send `{prefix}limit` naming
the limit that was hit (`tokensPerMinute` or `tokensPerMonth`). For a monthly quota, `Retry-After`
is the number of seconds until the period resets.

The platform MAY additionally send the de-facto rate-limit headers that OpenAI and Anthropic SDKs
read; it MUST NOT rely on clients reading them.

### 9.8 Data-plane errors

Errors on the data plane use each surface's **native error shape**, so every SDK raises its own
typed exception. Clients MUST rely on the HTTP status and the protocol `code`, not on `type`.

On `/openai`:

```json
{ "error": { "message": "Model 'gpt-4o' is not granted to kundeservice/support-assistant (prod).",
             "type": "invalid_request_error", "param": "model", "code": "model_not_allowed" } }
```

On `/anthropic`:

```json
{ "type": "error",
  "error": { "type": "permission_error",
             "message": "model_not_allowed: model 'claude-sonnet' is not granted to udvikling/coding-agent (dev)." } }
```

| Code | Status | OpenAI `type` (RECOMMENDED) | Anthropic `error.type` (RECOMMENDED) | Meaning |
| --- | --- | --- | --- | --- |
| `invalid_credential` | 401 | `invalid_request_error` | `authentication_error` | Unknown, expired or revoked key; invalid workload token; no binding |
| `model_not_allowed` | 403 | `invalid_request_error` | `permission_error` | `model` is neither a granted role nor a granted platform model |
| `boundary_violation` | 403 | `invalid_request_error` | `permission_error` | The only available source is outside the registration's boundary |
| `registration_pending` | 403 | `invalid_request_error` | `permission_error` | Not yet approved |
| `registration_suspended` | 403 | `invalid_request_error` | `permission_error` | Kill switch |
| `stage_mismatch` | 403 | `invalid_request_error` | `permission_error` | Credential used against a stage it was not issued for |
| `token_limit_exceeded` | 429 | `rate_limit_error` | `rate_limit_error` | §9.7 |

The Anthropic error shape has no `code` member, so the platform MUST begin `error.message` with the
code followed by a colon.

Upstream errors (4xx from the provider for a malformed body, 5xx, overload) SHOULD be passed through
in the same native shape, with credential and upstream identifiers removed.

---

## 10. Model Roles and Platform Models

### 10.1 Three layers

| Layer | Owner | Example | Visible to |
| --- | --- | --- | --- |
| Model role | application team (well-known or own names) | `chat`, `code`, `embed`, `summary` | the app's code and the `model` field |
| Platform model | platform team, in the catalogue | `chat-eu`, `chat-small-eu`, pinned `chat-eu@2026-12` | grant, catalogue, usage, `GET /models` |
| Upstream model | provider | a provider deployment name | the platform's own configuration only |

An application names model roles. Its code and configuration are therefore identical against
production, a twin and a replay platform; only the platform's mapping differs.

### 10.2 Resolution

When granting a request, the platform resolves each model role, per registration and stage, first
match wins:

1. the project's explicit mapping (`roleMapping`, §8.4);
2. a platform model whose name equals the model role (this is how a client pins: `chat-eu@2026-12`);
3. the request's `prefer` hints, if a platform model of that `family` is within the boundary and
   speaks the required protocols;
4. the tier's default for a well-known model role.

If none yields a model that meets the boundary, attestation floor and protocol requirements, the
model role is denied with a reason (§8.7 rule 1).

The platform team can move a model role to another platform model without any application
redeploying (§8.7 rule 5). Tools that insist on concrete model names MAY request a platform-model
name as the model role.

**Naming (RECOMMENDED, not enforced).** `{capability}[-{size}]-{boundary}` with an optional
`@yyyy-mm` pin. The boundary suffix is informative; the enforced boundary is the catalogue's
`geography`.

### 10.3 Protocol requirements

`roles[].protocols` states what the resolved model MUST speak. A model role requested with
`anthropic.messages` is granted only if its platform model is reachable over Messages natively, or
through translation the platform explicitly offers. Otherwise the grant denies it with reason
`protocol.unavailable`. A platform MUST NOT silently translate a protocol unless it advertises that
it does.

### 10.4 Client-side catalogue snapshots (informative)

A client MAY keep a committed snapshot of the catalogue (platform id, `catalogEtag`, per-model
protocols, geography, attestation, `deprecatedAfter`, and the last grant's resolution) to check
model roles, boundaries and protocols without a network call. A changed `catalogEtag` means the
snapshot may be stale; it is not an error. The snapshot is a client artefact and is not part of the
protocol.

---

## 11. Stages

A stage is a lifecycle slot inside one platform. The default set is:

| Stage | `developerKeys` | `developerKeyTtl` | `approval` |
| --- | --- | --- | --- |
| `dev` | `true` | `PT12H` | `none` |
| `test` | `false` | | `none` |
| `prod` | `false` | | `required` |

A platform MAY define other stages, and lists them all in `controlPlane.stages`. Each stage object:

| Member | Type | Meaning |
| --- | --- | --- |
| `developerKeys` | boolean | Whether people with a develop token may obtain keys at this stage |
| `developerKeyTtl` | duration | Lifetime of developer keys |
| `approval` | string | `none`, `required` or `auto` (approval is recorded but granted immediately, e.g. demo projects) |
| `keyOverlap` | duration | How long a replaced key stays valid after commit or secret-store rotation (default `PT0S`) |

Rules:

- The platform MUST reject a stage it does not list (`404 unknown_stage`).
- A client SHOULD validate the stage against discovery before calling L2.
- A developer tool running an application locally SHOULD use `dev`. It MAY use another stage only
  if that stage allows developer keys, or when it acts with an exchanged deploy token for that
  stage (for example, a CI integration test against `test`). It MUST NOT default to `prod`.
- How a client maps its own notion of environment (`Production`, `Staging`, `main` branch) to a
  stage is client configuration. An unmapped environment SHOULD be an error, not a default.

**One platform, stages inside** is the RECOMMENDED deployment: `test` traffic then runs against the
same catalogue as `prod`. A platform deployment per environment is also conformant; each is simply
a different platform URL.

---

## 12. Data Boundary

### 12.1 Geographies

A data boundary is a set of geography tokens:

| Token | Meaning |
| --- | --- |
| ISO 3166-1 alpha-2 code (`SE`, `DE`, `FR`) | That country |
| `EU`, `EEA` | Named zones; zone membership is platform knowledge |
| `global` | No restriction |
| `local` | The machine or network the platform runs on (twins, replay, local models) |

Tokens are compared case-insensitively. A set A is *within* a set B if every member of A is a
member of B or of a zone in B. `local` is within no geography but `local` and `global`.

### 12.2 Attestation

| Value | Means |
| --- | --- |
| `declared` | The provider's documentation states it |
| `discovered` | The cloud account reports it (region, data-zone deployment type) |
| `contractual` | A data-processing agreement or contract is recorded for the source |
| `local` | This machine or network |

A project's `attestationFloor` (§8.4) is satisfied by any attestation at or above it in the order
`local` < `declared` < `discovered` < `contractual`.

### 12.3 Enforcement

The platform MUST enforce the boundary:

1. **At exposure.** A platform model whose geography exceeds `dataBoundary.max` MUST NOT be offered.
2. **At grant.** A request's `dataBoundary` and the project's attestation floor filter model-role
   resolution. Unmeetable means `denied` with a reason.
3. **On every request.** The served geography MUST be within the registration's boundary, or the
   request fails with `403 boundary_violation`. It is written to the served-geography header and
   to usage.
4. **Fallback never crosses the boundary.** If the platform fails over to a secondary source, it
   MUST pick only one that meets the registration's boundary and attestation floor; otherwise the
   request fails.

The served-geography header is the platform's own claim. The evidence is the attestation behind
each source, visible in the catalogue.

### 12.4 The data plane's own location

Prompts pass through the platform's data plane, so its location counts. `dataBoundary.dataPlane`
and `dataBoundary.dataPlaneAttestation` MUST state where the data plane runs, and a registration's
boundary MUST contain it. A platform composed of an API-management data plane or a partner-hosted
service states that service's location with its own attestation.

---

## 13. Recording and Replay

### 13.1 Replay platforms

A **replay platform** answers inference from recorded scenarios instead of models. It is a
conformant platform at level `platform-lite` (§16): it serves discovery with `auth: null` and
`controlPlane.auth: "none"`, grants every request (unless configured to deny like a real platform),
mints keys without sign-in (RECOMMENDED prefix `aip_replay_`), and serves the L3 paths.

Because an application addresses model roles and reads configuration from the same variables
(§15), it runs unchanged against a replay platform. Replay platforms read the caller-context headers
(§9.5) as scenario variables, so a recorded answer can refer to, for example, the project name.

The scenario file format is not part of this protocol.

### 13.2 Recording against a platform

A **recording client** sits in front of a real platform: requests that match a scenario are
replayed; misses are forwarded to the platform and written as new scenarios. Protocol rules:

1. A recording client MUST register its own app in the **same project** as the application it
   records for, with app id `{app}-recorder`, at stage `dev`, with `recording: true`.
2. The platform MUST refuse `recording: true` with `403 recording_not_allowed` unless the project's
   policy allows recording at that stage.
3. A recording client MUST obtain a developer key (a person is accountable), MUST be interactive,
   and MUST NOT run in CI.
4. Usage is attributed to the project, app `{app}-recorder`, stage `dev`, and the person.
5. On stages that require approval, `recording: true` is a widening (§8.7 rule 4).

Recording a project's traffic under another project MUST NOT be possible: it would move a
production project's prompts into another project's usage and policy.

In this version recording happens on the client; the platform records the *policy* and attributes
the usage but cannot see what the client writes to disk. See Appendix A, issue 2.

---

## 14. Usage Attribution

### 14.1 What is attributed

Every L3 request MUST be attributed to `(project, app, stage, platformModel)`, and additionally to
the **person** when the credential is a developer key. Runtime credentials (deployment keys,
workload tokens, exchanged keys) never carry a person. Usage records hold tokens (input, output,
cached input where the upstream reports it) and request counts. The served geography SHOULD be
recorded.

Cost and pricing are outside this protocol.

### 14.2 GET /usage

```
GET /api/v1/usage?project=kundeservice&stage=prod&from=2026-12-01&to=2026-12-08&groupBy=app,platformModel
```

| Parameter | Meaning |
| --- | --- |
| `project` | Required unless the caller is an admin |
| `app`, `stage`, `developer` | Filters |
| `from`, `to` | Dates or timestamps; `to` exclusive |
| `groupBy` | Comma-separated: `project`, `app`, `stage`, `developer`, `platformModel`, `day` |
| `cursor` | Opaque continuation token from `next` |

```json
{
  "from": "2026-12-01T00:00:00Z",
  "to":   "2026-12-08T00:00:00Z",
  "groupBy": ["app", "platformModel"],
  "rows": [
    { "app": "support-assistant", "platformModel": "chat-eu",
      "requests": 18233, "inputTokens": 40211877, "outputTokens": 3120044, "cachedInputTokens": 12000000 },
    { "app": "support-assistant", "platformModel": "embed-eu",
      "requests": 5120, "inputTokens": 2201933, "outputTokens": 0 }
  ],
  "next": null
}
```

Visibility: a person sees their own developer usage and project-level aggregates of projects they
belong to; per-person rows of others are visible only to admins (§18).

---

## 15. Client Configuration Binding (RECOMMENDED)

This section is **not** part of the normative core. It describes how a client that starts or
deploys a workload SHOULD hand it the platform configuration, so that the same application reads
the same variables everywhere: against a replay platform, a twin, production, and in CI. Only the
values change.

### 15.1 Platform variables

A binding has a name (default `ai`); its upper-cased form `{N}` (default `AI`) prefixes the
variables.

| Variable | Value | Notes |
| --- | --- | --- |
| `{N}_URI`, `{N}_ENDPOINT` | `{platform}/openai/v1` | |
| `{N}_KEY` | the key | absent when the workload uses a workload token |
| `{N}_MODELNAME` | the default model role | e.g. `chat` |
| `{N}_MODELS` | every model role, comma-separated | `chat,embed` |
| `{N}_MODELNAME_{ROLE}` | each model role | `{ROLE}` is the model role upper-cased, every non-alphanumeric character replaced by `_` (`AI_MODELNAME_CHAT_SMALL=chat-small`). Two model roles that encode alike are a configuration error |
| `{N}_ANTHROPICURI` | `{platform}/anthropic` | when the request includes `anthropic.messages` |
| `{N}_PLATFORMURL`, `{N}_PROJECT`, `{N}_APP`, `{N}_STAGE` | the registration | for logs and support |
| `{N}_AUDIENCE`, `{N}_TOKENEXCHANGEURI` | `credentials.workload.audience`; `{platform}/oauth/token` | workload-token credentials only |

### 15.2 OpenAI SDK family

| Variable | Value |
| --- | --- |
| `OPENAI_BASE_URL` | `{platform}/openai/v1` |
| `OPENAI_API_KEY` | the key |

`OPENAI_MODEL` is not written; no official SDK reads it.

### 15.3 Anthropic SDK and Claude Code family

| Variable | Value |
| --- | --- |
| `ANTHROPIC_BASE_URL` | `{platform}/anthropic` |
| `ANTHROPIC_AUTH_TOKEN` | the key (sent as `Authorization: Bearer`) |
| `ANTHROPIC_API_KEY` | **empty string** |
| `ANTHROPIC_MODEL`, `ANTHROPIC_DEFAULT_OPUS_MODEL`, `ANTHROPIC_DEFAULT_SONNET_MODEL`, `ANTHROPIC_DEFAULT_HAIKU_MODEL`, `CLAUDE_CODE_SUBAGENT_MODEL` | the default model role |

`ANTHROPIC_API_KEY` is set empty so an inherited value cannot leave the process as `x-api-key` next
to the bearer token. All model-alias variables are set to the granted model role so that sub-agents
and background tasks never call a model name outside the grant.

### 15.4 Azure OpenAI SDK family

| Variable | Value |
| --- | --- |
| `AZURE_OPENAI_ENDPOINT` | `{platform}/openai/v1` |
| `AZURE_OPENAI_API_KEY` | the key |
| `AZURE_OPENAI_DEPLOYMENT` | the default model role |

Only the v1 API surface is served. Azure SDKs require HTTPS, so this family does not work against an
`http` loopback twin.

### 15.5 Binding rules

- The unprefixed families (`OPENAI_*`, `ANTHROPIC_*`, `AZURE_OPENAI_*`) can hold only one platform
  binding per process. A client MUST NOT write the same family twice into one workload.
- A workload gets at most one binding per platform.
- When the platform URL's host is loopback and the workload runs in a container, the client SHOULD
  rewrite the host to one the container can reach.

| Situation | `AI_URI` | `AI_KEY` | `AI_MODELNAME` |
| --- | --- | --- | --- |
| Replay platform | `http://localhost:{port}/openai/v1` | `aip_replay_…` | `chat` |
| Twin | `http://localhost:7300/openai/v1` | twin developer key | `chat` |
| Platform, `dev` | `https://ai.tangkraft.test/openai/v1` | developer key (Mikkel Lund, 12 h) | `chat` |
| CI integration, `test` | `https://ai.tangkraft.test/openai/v1` | short-lived deployment key | `chat` |
| Deployed, key | `https://ai.tangkraft.test/openai/v1` | deployment key from the secret store | `chat` |
| Deployed, workload token | same | *absent*; `AI_AUDIENCE` set | `chat` |

### 15.6 Credential delivery profiles (informative)

Only two credential types reach the data plane: a key and a workload token. These profiles are the
ways a deployer delivers one of them:

| Profile | Wire | Secret at rest | Rotation | Created by |
| --- | --- | --- | --- | --- |
| Developer key | key | the developer's local cache, stage TTL | expiry; revoke + re-mint | developer tool, as the person |
| Manual key | key | wherever the operator keeps it | manual | an operator through the portal |
| **Deployment key** (RECOMMENDED default) | key | the target's secret store | staged + commit (§8.9) | the deployer |
| Platform-written secret | key | the workload's secret store, written by the platform | by the platform, on schedule | deployer registers the target (§8.13) |
| Workload identity | workload token | none | none needed | deployer binds the principal (§8.12) |
| Federated token | workload token | none | none needed | deployer binds `iss` + `sub` |

The two token profiles may be combined with key exchange (§7.4) for SDKs that read a key once. The
normative rules for deploying clients are in §8.9.

---

## 16. Conformance

### 16.1 Platform levels

| Level | Serves | Typical implementation | What clients can do |
| --- | --- | --- | --- |
| `inference` | L0 + L3 | a gateway with no control plane | Use manual keys created by the operator. No registration |
| `platform-lite` | L0 + L2 without authentication + L3 | a replay platform; a test fake | Register and mint without sign-in; grants are normally always active |
| `platform` | L0 – L3 | a production platform; a twin; a partner platform | The full flow: sign-in, registration, approval, credentials |

A platform at level `platform` MUST implement §6, §7.1, §7.5, §8.2–§8.11, §9, §11, §12 and §14.

### 16.2 Optional features

| Feature | Advertised by | Sections |
| --- | --- | --- |
| Brokered sign-in | `auth.brokered: true` | §7.2 |
| Pipeline token exchange | `auth.tokenExchange` | §7.3 |
| Workload tokens on L3 | `credentials.workload` | §8.12, §9.2 |
| Key exchange | `auth.tokenExchange.keyExchange: true` | §7.4 |
| Platform-written secrets | `credentials.vaultWriter` | §8.13 |
| Anthropic Messages | `anthropic.messages` in `models.protocols` | §9.1, §9.3 |
| Recording | project policy | §13.2 |

### 16.3 Client classes

| Class | Implements | Example |
| --- | --- | --- |
| Inference client | §9 and §15 (reads the variables) | any application using an official SDK |
| Developer client | §6, §7.1, §8.2–§8.8, §15 | a CLI, an IDE plug-in, a local orchestrator |
| Deploying client | §6, §7.1 or §7.3, §8.6–§8.13 | a CI step, an infrastructure-as-code provider |
| Admin client | §7.5 admin, §8.5, §8.10, §8.11, §14 | the platform portal |

### 16.4 Conformance suite

A client-side conformance suite, runnable against any platform URL, SHOULD accompany this
specification before third parties build on it. It exercises discovery and origin rules, grants
(active, capped, denied, pending, widening), credential holder derivation, staged commit, the kill
switch bound, model resolution, error shapes and headers.

---

## 17. Security Considerations

**Discovery spoofing.** A client's platform URL can be changed by files in a cloned repository. The
origin rules (§6.4) ensure a document cannot claim another platform's id, cached tokens are keyed on
the fetched origin, and identity-provider endpoints come from the issuer's own metadata unless the
platform brokers on its own origin. Clients should show where a URL came from before the first
sign-in.

**Scope separation.** Developer machines hold only develop-scoped refresh tokens. A leaked laptop
token can register at `dev` and mint developer keys for the person's own projects; it cannot
approve, suspend, rebind deployers or reach `test`/`prod`. Admin tokens use step-up and are not
persisted.

**Deployer bindings.** Trusting an issuer grants nothing; only an exact `(issuer, subject)` binding
does. Wildcards on approval stages are refused because CI subjects for pull requests can run
untrusted code. The exchanged token names one project and one stage.

**Holder derivation.** Clients cannot choose whether a key is a developer or a deployment key, so a
developer cannot mint a key without a person attached, and a pipeline cannot mint one that looks
personal.

**Inert until approved.** Credentials minted while pending are refused on L3. A deploy cannot
smuggle a working production credential past approval, and widening an approved grant creates a
revision rather than taking effect.

**Kill switch.** Suspension is checked on every request with a bounded cache (§8.10). Platforms must
not rely on identity-provider role removal, which does not revoke issued tokens.

**Key handling.** Keys are returned once and stored hashed. Keys must be distinguishable from JWTs.
Deployment keys belong in a secret store; deployment state that may be cached and restored by CI
jobs (including pull-request jobs) must hold at most a credential id and expiry. All credential
headers are stripped before the upstream call.

**Workload binding.** One `(issuer, subject)` maps to one registration, and binding requires proof
of control; otherwise a deployer could bind someone else's workload identity and spend under their
registration, or bind its own to several registrations.

**Secret-store targets.** A `(store, secret)` is bound to one registration, and the writer principal
is granted access to that one secret only. Otherwise a registration could direct the platform to
overwrite another application's secret.

**Caller context.** Reserved keys are set by the platform, so an application cannot claim another
project in upstream headers or replay variables.

**Boundary claims.** The served-geography header is a claim by the platform. Auditors should rely on
the attestation in the catalogue and on the data plane's declared location (§12.4).

**Transport.** `http` is allowed only on loopback. Twins with `http` URLs therefore cannot be
reached across a network.

**Upstream secrets.** A platform implementation necessarily holds every provider secret. Partner
implementations are therefore trusted code; this protocol does not protect against the platform
itself.

---

## 18. Privacy Considerations

**Personal usage.** Developer-key usage is attributed to a person and is personal data. A platform
that issues developer keys MUST define a retention period for per-person usage, MUST restrict
per-person rows to the person and administrators, and SHOULD aggregate or delete them after the
retention period.

**Caller context.** `developer` is sent upstream as a header for developer keys. Platforms SHOULD
send a pseudonymous identifier rather than an e-mail address, and SHOULD NOT send it to upstream
providers that are not data processors under the platform's agreements.

**Recorded scenarios contain personal data.** A recording client writes real prompts and completions
to files, usually committed to a source repository. Those prompts routinely contain names, e-mail
addresses, customer data and secrets that a developer pasted while testing. Implementations of
recording clients SHOULD redact secrets by default, SHOULD replace caller-context values with
variables, and SHOULD warn before writing. This draft defines no redaction of personal data, and
projects that permit recording should treat scenario folders as containing personal data (Appendix
C, issue 2).

**Logs.** Platforms SHOULD NOT log prompt or completion bodies by default. Where they do, the
retention, access and geography of those logs fall under the same data boundary as the requests.

**Token caches.** Developer tools keep refresh tokens and developer keys on disk. They SHOULD store
them outside the source tree, with owner-only file permissions, keyed by platform id, and SHOULD
offer a mode that does not cache developer keys for stricter organisations.

---

## 19. Proposed Registries

None of these registries exists. This section proposes them for a future registration, and the
namespace URI `https://aip.example/ns/` is a placeholder for a URI to be assigned.

### 19.1 Well-known URI

| URI suffix | Change controller | Reference |
| --- | --- | --- |
| `ai-platform` | the editors of this document | §6 |

### 19.2 Contract identifiers

| Value | Reference |
| --- | --- |
| `ai-platform/1` | this document |

### 19.3 Problem and error codes

`type` URI: `https://aip.example/ns/problem/{code}`.

| Code | Status | Surface | Meaning |
| --- | --- | --- | --- |
| `invalid_credential` | 401 | L3 | §9.8 |
| `scope_required` | 403 | L2 | The token lacks the required scope (RFC 6750 §3.1 `insufficient_scope`) |
| `model_not_allowed` | 403 | L3 | §9.4 |
| `boundary_violation` | 403 | L3 | §12.3 |
| `registration_pending` | 403 | L3, L2 | §8.7 |
| `registration_suspended` | 403 | L3, L2 | §8.10 |
| `stage_mismatch` | 403 | L3, L2 | Credential or token used on another stage or project |
| `deployer_not_bound` | 403 | L2 (on L1 as `invalid_grant`, §7.3) | §7.3, §8.11 |
| `app_owned_elsewhere` | 403 | L2 | §8.6 |
| `not_a_member` | 403 | L2 | §8.6 |
| `recording_not_allowed` | 403 | L2 | §13.2 |
| `vault_target_taken` | 403 | L2 | §8.13 |
| `not_found` | 404 | L2 | Unknown or invisible project, app or credential |
| `unknown_stage` | 404 | L2 | §11 |
| `conflict` | 409 | L2 | Duplicate project id |
| `workload_bound_elsewhere` | 409 | L2 | §8.12 |
| `revision_changed` | 409 | L2 | §8.10 |
| `invalid_request` | 422 | L2 | Malformed body or identifier |
| `holder_mismatch` | 422 | L2 | §8.8.1 |
| `deployer_subject_not_exact` | 422 | L2 | §8.11 |
| `token_limit_exceeded` | 429 | L3 | §9.7 |

### 19.4 OAuth parameters and token types

| Name | Kind | Reference |
| --- | --- | --- |
| `ai_project` | token request parameter | §7.3 |
| `ai_stage` | token request parameter | §7.3 |
| `ai_project`, `ai_stage`, `ai_subject_iss` | JWT claims | §7.3 |
| `https://aip.example/ns/token-type/key` | token type URI | §7.4 |

### 19.5 Protocol identifiers

| Value | Means |
| --- | --- |
| `openai.chat` | OpenAI Chat Completions |
| `openai.responses` | OpenAI Responses |
| `openai.embeddings` | OpenAI Embeddings |
| `anthropic.messages` | Anthropic Messages |

### 19.6 Model kinds

`chat`, `embedding`. Further values by registration.

### 19.7 Grant reason codes

| Code | Meaning |
| --- | --- |
| `limits.capped` | A requested limit was reduced to policy |
| `boundary.unmeetable` | No model within the boundary for a model role |
| `attestation.below_floor` | No model meets the attestation floor |
| `protocol.unavailable` | No model speaks a required protocol |
| `role.unknown` | The model role is not mapped and not well-known |
| `approval.required` | Pending operator approval |
| `recording.not_allowed` | Recording requested but not permitted |

### 19.8 Secret-store kinds

`azure-key-vault`, `hashicorp-vault`, `kubernetes-secret`. Further values by registration.

### 19.9 Scopes (abstract)

`develop`, `deploy`, `admin`. The concrete scope strings are platform-specific and advertised in
`auth.scopes`.

---

## 20. References

### 20.1 Normative references

- **[RFC2119]** Bradner, S., "Key words for use in RFCs to Indicate Requirement Levels", BCP 14, RFC 2119, March 1997.
- **[RFC8174]** Leiba, B., "Ambiguity of Uppercase vs Lowercase in RFC 2119 Key Words", BCP 14, RFC 8174, May 2017.
- **[RFC6749]** Hardt, D., Ed., "The OAuth 2.0 Authorization Framework", RFC 6749, October 2012.
- **[RFC6750]** Jones, M. and D. Hardt, "The OAuth 2.0 Authorization Framework: Bearer Token Usage", RFC 6750, October 2012.
- **[RFC7517]** Jones, M., "JSON Web Key (JWK)", RFC 7517, May 2015.
- **[RFC7519]** Jones, M., Bradley, J. and N. Sakimura, "JSON Web Token (JWT)", RFC 7519, May 2015.
- **[RFC7636]** Sakimura, N., Ed., Bradley, J. and N. Agarwal, "Proof Key for Code Exchange by OAuth Public Clients", RFC 7636, September 2015.
- **[RFC8414]** Jones, M., Sakimura, N. and J. Bradley, "OAuth 2.0 Authorization Server Metadata", RFC 8414, June 2018.
- **[RFC8615]** Nottingham, M., "Well-Known Uniform Resource Identifiers (URIs)", RFC 8615, May 2019.
- **[RFC8628]** Denniss, W., Bradley, J., Jones, M. and H. Tschofenig, "OAuth 2.0 Device Authorization Grant", RFC 8628, August 2019.
- **[RFC8693]** Jones, M., Nadalin, A., Campbell, B., Ed., Bradley, J. and C. Mortimore, "OAuth 2.0 Token Exchange", RFC 8693, January 2020.
- **[RFC8707]** Campbell, B., Bradley, J. and H. Tschofenig, "Resource Indicators for OAuth 2.0", RFC 8707, February 2020.
- **[RFC9457]** Nottingham, M., Wilde, E. and S. Dalal, "Problem Details for HTTP APIs", RFC 9457, July 2023.
- **[RFC3339]** Klyne, G. and C. Newman, "Date and Time on the Internet: Timestamps", RFC 3339, July 2002.
- **[OpenAI.API]** OpenAI, "API Reference" (Chat Completions, Responses, Embeddings, Models, error objects), https://platform.openai.com/docs/api-reference.
- **[Anthropic.Messages]** Anthropic, "Messages API", "Count tokens", "Models" and "Errors", https://docs.anthropic.com/en/api/messages.

### 20.2 Informative references

- **[OIDC.Discovery]** Sakimura, N., Bradley, J., Jones, M. and E. Jay, "OpenID Connect Discovery 1.0".
- **[RFC9396]** Lodderstedt, T., Richer, J. and B. Campbell, "OAuth 2.0 Rich Authorization Requests", RFC 9396, May 2023.
- **[RFC6648]** Saint-Andre, P., Crocker, D. and M. Nottingham, "Deprecating the "X-" Prefix and Similar Constructs in Application Protocols", RFC 6648, June 2012.
- **[ISO3166-1]** ISO, "Codes for the representation of names of countries and their subdivisions – Part 1: Country code".
- **[ClaudeCode.Gateway]** Anthropic, "Claude Code: LLM gateway configuration" and "Model configuration", https://code.claude.com/docs.
- **[GitHub.OIDC]** GitHub, "About security hardening with OpenID Connect" (subject claim formats).

---

## Appendix A. Open issues

These questions are open in this draft. Where the editors lean one way, the issue carries their
current recommendation.

1. **Recording on production-tier projects**. Should project policy carry
   `recording.stages` so that recording is allowed only at `dev`, or should recording be allowed
   only in experiment-tier projects? *Recommended: per-stage policy, `dev` only.* §8.4 already
   models `recording.stages`.
2. **Platform-enforced recording**. Should the recorder be a platform-side L2 capability
   (the platform writes scenarios and can redact) rather than a client? This is also where a
   personal-data redaction pass would live (§18). *Recommended: later.*
3. **Keyless developer runs**. Should a platform issue developers a workload-style identity
   so local runs need no key? *Recommended: developer keys for now.*
4. **Default deployed credential**. Deployment key everywhere, or workload tokens wherever
   the runtime supports them? *Recommended: deployment key, with workload tokens available.*
5. **Production deploys by people**. Should platforms be able to bind people to approval
   stages at all? *Recommended: never for `prod`; personal bindings for `test` are fine.* This draft
   says SHOULD NOT (§8.11); it could become MUST NOT.
6. **Workload-token refresh in runtimes without SDK support**. Some cloud SDKs refresh workload
   tokens themselves and some do not. Specify a credential sidecar protocol, or rely on documenting
   each cloud SDK plus key exchange (§7.4)? *Recommended: document the SDK route
   first.*
7. **Who creates projects**. Admins and seeds only, or any member? *Recommended: admins
   and seeds* (`selfServiceProjects: false`).
8. **Developer keys off disk**. Should a stage advertise `cacheDeveloperKeys: false` for
   strict organisations, so clients mint per start? *Recommended: yes.*
9. **Anthropic-to-OpenAI translation**. Should translation be advertised in discovery
    (for example a `translation` flag per protocol) so clients can see it? *Recommended: native
    protocols only, until there is a concrete need for translation.*
10. **Third-party adoption and the conformance suite**. The suite (§16.4) should exist before
    third parties implement the protocol.
11. **MCP surface.** `inference.mcp` and `{platform}/mcp` are reserved but unspecified.
12. **Caller-context prefix.** RFC 6648 discourages `x-` prefixes. Should a neutral default (for
    example `ai-platform-`) be RECOMMENDED? The prefix is advertised in discovery, so a platform can
    choose another without breaking clients.
13. **Tier management.** Tiers are platform configuration and invisible to the protocol except as
    effective policy. A platform hosted by another organisation may need an L2 tier API.
14. **App ownership transfer.** §8.6 says the owner transfers an app record to another deployer
    binding, but this draft does not yet define the endpoint.
15. **Name and namespace.** The well-known suffix `ai-platform`, the contract identifier and the
    `https://aip.example/ns/` namespace need an owner before registration.
16. **The name of the attribution unit.** This draft calls it a *project* (`/projects/{p}`,
    `ai_project`, `AI_PROJECT`). Organisations already use that word, and its neighbours
    (solution, product, initiative, customer, cost centre), for other things, and they draw the
    boundary in different places. Two questions: (a) which neutral term the wire should use, and
    (b) whether discovery should let a platform advertise the label people see in its tools (for
    example `terminology.project: "Solution"`) so the wire name can stay fixed while each
    organisation keeps its own word. *No recommendation yet; comments especially welcome.*
17. **Platform approval beside CI approval.** CI systems can already require a reviewer before a
    deploy to a protected environment. Platform approval (§4.3) is about AI access, not about the
    release, but a team may experience it as two approvals. Should a tier be able to accept "the
    deploy came from a protected environment with required reviewers" as approval, at least for
    grants that stay within the tier's defaults?
18. **Default pending behaviour.** `fail` is RECOMMENDED (§8.7). Should the protocol require
    `wait` to carry a timeout, so that no implementation can block a CI runner indefinitely?

## Appendix B. Diagrams (informative)

These diagrams summarise rules stated normatively elsewhere. Where they disagree with the text, the
text wins.

### B.1 Who runs what

```
                         ┌──────────────── operated by the platform team ────────────────┐
                         │                                                               │
  people ──── browser ──▶│  home.tangkraft.test   portal (UI only, optional, any origin)  │
                         │        │ uses L2 like any other client                        │
                         │        ▼                                                      │
  developer tools ──────▶│  ai.tangkraft.test     the platform: one origin                │
  deploying clients ────▶│     /.well-known/ai-platform   L0 discovery                    │
  workloads ────────────▶│     /oauth/…                   L1 sign-in (or the IdP's own)   │
                         │     /api/v1/…                  L2 control plane                │
                         │     /openai/v1  /anthropic     L3 data plane                   │
                         │        │                                                      │
                         │        ▼                                                      │
                         │  model sources: cloud model services, hosted EU inference,    │
                         │  self-hosted models, replay                                   │
                         └───────────────────────────────────────────────────────────────┘
        ▲                                   ▲
        │ trusts                            │ trusts
  identity provider (people)          CI OIDC issuer (pipelines)
```

Application teams own only their applications and their CI. They configure one value, the platform
URL.

### B.2 Which actor uses which layer

| Actor | L0 discovery | L1 sign-in | L2 control plane | L3 data plane |
| --- | --- | --- | --- | --- |
| Developer tool | yes | device flow (§7.1) | own registrations at `dev`, own developer keys | the developer's app, with a developer key |
| Deploying client (CI) | yes, or derive offline | token exchange (§7.3) | registrations and deployment keys for bound stages | no |
| Workload | no | optional key exchange (§7.4) | no | yes, the only layer it uses |
| Operator | yes | interactive, step-up | approve, suspend, deployers, projects, usage | no |
| Portal | yes | as the signed-in person | on behalf of that person | no |

### B.3 Grant states

```
                               PUT request
                                    │
          ┌─────────────────────────┼──────────────────────────────┐
          │ a requirement           │ stage needs approval         │ no approval needed
          │ cannot be met           │                              │ and policy met
          ▼                         ▼                              ▼
     ┌─────────┐   deny       ┌─────────┐    approve           ┌──────────┐
     │ denied  │◀─────────────│ pending │ ────────────────────▶│  active  │
     └─────────┘  (operator)  └─────────┘    (operator)        └──────────┘
   always with a reason,                                          │     ▲
   never a silent downgrade                           widening PUT │     │ approve revision
          ▼     │                   ▼                              ▼
                                                   active + pendingRevision
                                                   (the approved grant keeps serving)

   suspend ⇄ resume (operator) sets `suspended` on an active grant; L3 then refuses every
   credential of the registration within 10 s (§8.10).
```

Narrowing a grant takes effect at once and needs no approval.

### B.4 Credential lifecycle

```
 developer key:   mint ──▶ live ──▶ expired | revoked
                          (12 h at dev; reused until 1/3 of its life is left)

 deployment key:  mint ──▶ staged ──commit──▶ live ──▶ expired | revoked
                     │       (valid on L3 once            │
                     │        the grant is active)        └── replaced key revoked after keyOverlap
                     └── deploy failed: no commit; the old key keeps working
```

### B.5 From model role to upstream

```
  app code            grant (per registration)      platform catalogue          model source
  model: "chat"  ───▶ chat → chat-eu           ───▶ chat-eu = deployment   ───▶ provider's own
                      (boundary EU checked here)     in Sweden, attested        identifier
                                                     "discovered"               (never exposed)
```

The application only ever sees the model role. The operator can point `chat` at another platform
model; on stages that require approval that change is logged and may need approval (§8.7 rule 5).
