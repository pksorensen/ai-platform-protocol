# AI Platform Protocol 1.0

```
Contract identifier:  ai-platform/1
Document:             AI Platform Protocol 1.0, Draft 3
Date:                 2026-12-14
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

Optionally, a platform also governs **tools**: it publishes the tools of upstream tool servers in a
catalog, grants them to groups of people and workloads, and serves them on one Model Context
Protocol endpoint, so a coding agent or an application reaches every tool it may use through the
same platform URL and under the same accountability as its models.

Any client can implement it: a command-line tool, a CI script, an infrastructure-as-code provider,
or an orchestration framework. Any platform can implement it: a purpose-built gateway, an API
management product with a small control-plane service beside it, or a partner's hosted offering.

## Status of This Document

This is Draft 3 of version 1.0 of the protocol, contract identifier `ai-platform/1`, dated
2026-12-14. Open questions are listed in Appendix A. Comments on this draft are
welcome.

Draft 2 added governed tools: a tool catalog, groups and their membership, catalog grants, access
requests, tool approvals, the MCP surface at `{platform}/mcp` and tool activity (§4.6, §8.14–§8.20,
§9.9, §14.3).

Draft 3 is the result of building platforms against Draft 2 in front of real model services and
API-management products, and of running a conformance probe against them. It defines what an
**upstream** is and what a **platform component** is (§2.3, §5.2), and then says what the platform
must do at the boundary between the two: which request members only the platform may set (§9.10),
what it may relay from an upstream's answer (§9.11), how it answers when an upstream refuses
(§9.7, §9.8), when a minted key becomes usable (§8.8.1), and what a grant's limits and a model's
geography may claim (§8.7, §12). It adds optional deployment topologies (§4.7), the removal of a
registration (§8.21) and a list of conformance rows (Appendix C).

**Draft 3 is not purely additive.** Unlike Draft 2, it adds requirements to sections that every
conformant platform implements (§5.2, §6.3, §8.7, §8.8, §8.10, §9, §10.3, §12, §14.2), so a platform
that conformed to Draft 2 may not conform to Draft 3; `CHANGELOG.md` lists each such requirement. It
also adds a few requirements on clients. No member changes its wire type, but two values are
reinterpreted and one member that Draft 2 required is now conditional (§5.3). The contract
identifier stays `ai-platform/1`, because the protocol is still a draft and may change before 1.0
is final. Section numbers of Draft 2 are unchanged; new sections are added without renumbering
any existing one.

**Added after Draft 3.** This text carries two optional features that are not part of the published
Draft 3. Agent setup (§8.22) has the discovery member `agentSetup` and issues 43–45 in Appendix A.
Protocol definitions, with realtime transcription as the first (§9.12), have the protocol
identifier `openai.realtime.transcription`, two limit names, the usage member `units` and issues
46–47. Both are marked *added after Draft 3* where they appear, and they add no requirement for a
platform or a client that does not use them. Issues 48–50 in Appendix A are open questions only:
which agents a platform can run, a platform as another platform's upstream, and the identity of an
unattended client.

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
| Applications | `support-assistant`, `ticket-worker`, `coding-agent`, `agent-setup` (§8.22, added after Draft 3) |
| Model roles | `chat`, `chat-small`, `code`, `embed`, `dictation` (§9.12, added after Draft 3) |
| Platform models | `chat-eu`, `chat-small-eu`, `code-eu`, `embed-eu`, `chat-global`, `transcribe-eu` (§9.12, added after Draft 3) |
| CI subjects | `repo:tangkraft/kundeservice:ref:refs/heads/main`, `…:pull_request`, `…:environment:prod` |
| Service coordinator (a person who uses tools) | Sara Holt, `sara.holt@tangkraft.test` |
| Connectors (tool sources) | `field-service` at `https://tools.tangkraft.test/field-service/mcp`, `manuals` at `https://tools.tangkraft.test/manuals/mcp` |
| Tools of `field-service` | `list_installed_base`, `get_machine`, `list_service_orders`, `create_service_order`, `list_spare_parts`, `delete_service_order` (never activated) |
| Groups | `service-team`, `engineering`, `platform-admins` |
| App role claim values | `Tangkraft.Service`, `Tangkraft.Engineering` |
| Manager of declared entries | `code:tangkraft-platform` (the platform team's configuration repository) |
| MCP server name | `platform` |

## Table of Contents

1. Introduction
2. Conventions and Terminology
3. Actors
4. Protocol Overview (with five flows)
5. Common Rules
6. Discovery (L0)
7. Sign-in for People and Pipelines (L1)
8. Control Plane (L2), including governed tools (§8.14–§8.20) and agent setup (§8.22)
9. Data Plane (L3), including the MCP surface (§9.9)
10. Model Roles and Platform Models
11. Stages
12. Data Boundary
13. Recording and Replay
14. Usage Attribution, including tool activity (§14.3)
15. Client Configuration Binding (RECOMMENDED)
16. Conformance
17. Security Considerations
18. Privacy Considerations
19. Proposed Registries
20. References

Appendix A. Open issues
Appendix B. Diagrams (informative)
Appendix C. Conformance rows
Appendix D. Considered and not adopted (informative)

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
| **L3 Data plane** | Run inference; optionally call governed tools (§9.9) | applications (workloads); for tools also the agents people run |

Five design principles constrain everything below:

1. **One URL.** A client is configured with the platform URL and nothing else. All other locations
   are discovered or derived from fixed paths.
2. **Applications talk to a platform, never to a provider.** Providers are hidden behind the
   platform. A client never needs a provider's model identifier or credential, and the platform
   never hands it one (§9.4, §17).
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
- billing. Usage is reported in tokens, or in another unit that a protocol definition names (§9.12,
  added after Draft 3); cost is the platform's business;
- how a connector reaches its upstream tool server: source definitions beyond their `type`, upstream
  credentials, headers and secrets, and how often tools are re-read. A connector's `source` (§8.16)
  is opaque to clients.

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
- `{prefix}` denotes the platform's `callerContext.headerPrefix` (§6.3), for example `ai-platform-`.
  It names both the caller-context request headers (§9.5) and the protocol's own data-plane response
  headers (§9.6, §19.18).
- JSON examples may contain `…` for elided content and `//` comments; neither is valid on the wire.
- A bracketed row id such as [D9.4-6] after a requirement names the conformance row that tests it
  (Appendix C). Row ids are stable labels: a row keeps the id it was first given even when the
  requirement it tests lives in another section, so the number in an id is not a section pointer.
  A requirement that cannot be observed from outside the platform is marked *(audit)* instead.
- Model families in examples (`example-chat-1`) are illustrative and name no real model.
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
| **Upstream model** | A provider's own model or deployment identifier. Not part of the protocol: a client never needs one, and §9.4 limits where one can appear. |
| **Platform component** | A service that is configured by the platform's control plane and that refuses requests on the platform's own state (a grant, a suspension, a revocation, a limit the platform counts): the platform's own gateway, an API-management product the control plane configures, a proxy the operator runs that holds the platform's limits. Everything a client reaches at the platform URL is a platform component (§5.2). Neither holding a limit nor being contracted as a data processor makes a service a platform component. |
| **Upstream** | A service beyond the platform components that the platform forwards to: for inference a model service (a provider's API, a hosted routing gateway, a model server); for governed tools the tool server behind a connector (§8.16). An upstream does not enforce this protocol and is called with a credential the platform holds for it (§17). A model service the operator runs itself is still an upstream unless it is a platform component by the definition above. §9.10 and §9.11 concern model services only. |
| **Upstream credential** | A credential the platform holds or creates to call an upstream: a shared key, one of a pool, a key per registration or per platform key, or a federated identity (§17). |
| **Upstream identifier** | A value that names something on an upstream's side (§9.11). |
| **Platform-owned member** | A request body member or header that only the platform may set or choose a value for, because it changes where a request is processed, what the upstream keeps, what it costs, how it is routed, or to whom it is attributed (§9.10). |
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
| **Tool catalog** | The governed list of catalog entries a platform offers to people and workloads (§8.15). Distinct from the *model catalogue* of §8.3. |
| **Catalog entry** | One item of the tool catalog, identified by `(kind, id)`. This version defines one kind, `connector`; further kinds are reserved (§19.10). |
| **Connector** | An upstream tool source (in this version an MCP server) together with the tools the platform publishes from it (§8.16). |
| **Tool** | One upstream tool, published through the platform under its exposed tool name. |
| **Exposed tool name** | The name under which the platform lists and calls a tool on `/mcp`: `{connectorId}_{upstreamToolName}` (§9.9.3). |
| **Group** | The only thing tool access is granted to. Its members are people and workloads, named by membership rules (§8.14). |
| **Membership rule** | A rule that makes a principal a member of a group: an explicit person, an identity-provider claim value, or a workload selector (§8.14.2). |
| **Catalog grant** | A grant of tools of one catalog entry to one group (§8.17). Never to a person. Not to be confused with a *grant* (§8.7), which is the answer to a registration request. |
| **Access request** | A person's request for a catalog grant to one of their groups, or to join a group, decided by an owner or an administrator (§8.18). |
| **Tool approval** | A held call of a tool whose policy is `ask`; once approved, the identical call runs once (§8.20). |
| **Manager** | The declarer that owns an entry, recorded as `managedBy` (§8.19). Entries without a manager are owned by whoever edits them through the control plane. |
| **Principal** | Who is calling on `/mcp`: a person, a workload, or both (§9.9.2). |

---

## 3. Actors

| Actor | Who | Holds | Uses |
| --- | --- | --- | --- |
| **Platform** | The service implementing L0–L3, made of one or more platform components (§2.3). | Signing keys (when acting as token issuer), upstream credentials or the identities used in their place (§17), the registration store. | — |
| **Operator** | The platform team, including administrators such as Anders Berg. | Admin-scoped tokens, obtained interactively with step-up authentication. | L2 administrative endpoints (approve, suspend, deployers, projects). |
| **Developer** | A person building an application, such as Mikkel Lund. | A refresh token with the develop scope; developer keys. | L1 device flow; L2 at stage `dev`; on a platform with governed tools, `/mcp` through their agent (§9.9). |
| **Tool user** | A person whose agent uses governed tools, such as Sara Holt. Often also a developer. | A develop-scoped token, or a developer key. | L1 device flow; L2 catalog, groups and access requests (§8.14–§8.18); L3 `/mcp` only (§9.9). |
| **Deployer** | A pipeline (a CI job) or, where bound, a person deploying an application to `test` or `prod`. | A short-lived deploy-scoped token, usually obtained by token exchange from the CI system's own OIDC token. | L1 token exchange; L2 registration, credential and binding endpoints. |
| **Workload** | The running application. | One key, or a workload token. | L3 only, including `/mcp` with its key where tools are governed. A workload never calls L2. |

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
 workloads ───▶ │ L3  /openai/v1/...   /anthropic/v1/...   /mcp  inference; tools (OPTIONAL)            │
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

### 4.6 Flow 5: an agent using governed tools (informative)

**Why this flow exists.** Agents are useful in proportion to the tools they can call, and every
tool an agent can call is a way into a business system. Without a platform, each person wires each
tool server into each agent with a credential of its own, and nobody can say who may call what, or
who did. With governed tools the platform team publishes tools once, grants them to **groups**
rather than to people, so that access follows roles, and the agent reaches all of them through one
MCP endpoint at the platform URL with the credential the person already has. A tool whose effect
matters is published with the policy `ask`: each call waits for a person who answers for it.

Sara Holt is a service coordinator at Tangkraft. Her identity provider gives her the app role
`Tangkraft.Service`, and the platform team has declared a group `service-team` whose members are
everyone with that role. The group holds a catalog grant on four tools of the connector
`field-service`; `create_service_order` has the policy `ask`. Anders Berg owns the connector.

```
 Sara's agent                     Platform                               Upstream tool server       Anders Berg
 (MCP host)                       ai.tangkraft.test                      tools.tangkraft.test        (owner)
      │ GET /.well-known/ai-platform  │                                          │                       │
      │──────────────────────────────▶│ inference.mcp.url = …/mcp                │                       │
      │ POST /mcp tools/list          │                                          │                       │
      │   (developer key or token)    │ Sara → roles: Tangkraft.Service          │                       │
      │──────────────────────────────▶│   → group service-team → catalog grant   │                       │
      │◀── 4 tools, field-service_… ──│                                          │                       │
      │ tools/call field-service_list_service_orders {serial}                    │                       │
      │──────────────────────────────▶│ policy direct → forward ────────────────▶│                       │
      │◀────────── result ────────────│◀─────────────────────────────────────────│ activity: ok          │
      │ tools/call field-service_create_service_order {serial, summary, …}       │                       │
      │──────────────────────────────▶│ policy ask → hold, approval ta_…         │                       │
      │◀── isError, approval_required,│─────────────── approvalUrl ──────────────────────────────────────▶│
      │    approvalUrl                │◀──────────── POST /api/v1/tool-approvals/ta_…/decide approve ─────│
      │ same call, same arguments     │                                          │                       │
      │──────────────────────────────▶│ approval matches digest → consumed ─────▶│                       │
      │◀────────── result ────────────│◀─────────────────────────────────────────│ activity: held → ok   │
```

Later Sara needs `list_spare_parts`, which `service-team` does not hold. The catalog shows it to her
as *requestable*. She requests it for `service-team` with a reason (§8.18); Anders, as owner of the
connector, approves; on her agent's next `tools/list` the tool is there. Nobody granted anything to
Sara herself: had she left the service role, the request would have stopped applying to her with
it.

The same group can contain workloads. The application `ticket-worker` in project `kundeservice`
calls the same tools on `/mcp` with its own key, because `service-team` names its registration
(§8.14.2). Tool calls are recorded as tool activity (§14.3), not as token usage.

### 4.7 Deployment topologies (informative)

The protocol fixes what a client observes at the platform URL (§5.2), not which software stands
there. Three arrangements are known to satisfy the same-origin rule. In each the client sees one
origin and one key; what moves is which platform component does the per-request work.

```
(a) full front               (b) thin passthrough            (c) the organisation's gateway is the origin

 client                       client                          client
   │ platform key               │ platform key                  │ platform key = the gateway's own key
   ▼                            ▼                               ▼
 platform  parse, resolve,    platform  check key, grant,     API-management ─ /api/v1, /.well-known ─▶ control plane
   │       meter, rewrite       │       kill switch; forward    │  (configuration written by the control plane)
   │ upstream credential        │ an upstream credential        │ /openai, /anthropic
   ▼                            ▼ per platform key              ▼ upstream credential or federated identity
 upstream                     upstream                        upstream
```

- **(a) Full front.** The platform parses each request and answer, resolves the model, counts
  tokens and writes its own errors. The upstream sees only the platform's credential.
- **(b) Thin passthrough.** The platform checks the key, the grant and the registration's state,
  swaps the key for an upstream credential held for that platform key (§8.8.1), and forwards the
  body unparsed except for `model` and the platform-owned members (§9.10). The upstream credential
  can mirror the grant's limits as a backstop, but a limit is enforced only by a platform component
  (§8.7 rule 6, §9.7); a platform that learns token counts only later, from the upstream's usage
  report, cannot bound a token limit and leaves it out of the grant. Topology (b) is conformant only toward an upstream that serves
  exactly the model it is asked for and has no request member or header, other than the ones a
  platform can check without rewriting the body, through which a caller can choose a model,
  provider, route, region or attribution. A routing gateway does not meet that condition; a
  platform reaches one through topology (a).
- **(c) The organisation's API-management product is the origin.** It routes `/.well-known` and
  `/api/v1` to a small control plane and sends `/openai` and `/anthropic` to the upstream. The
  control plane writes the product's configuration: a subscription key per platform key, the model
  check, the limits, the error shapes and the response headers. The product is then a platform
  component (§2.3), so the platform key it receives is not sent to an upstream. What such a product
  typically cannot do, measured on one product unless marked *docs*:
  - accept more than one key header per API (§6.3 `keyHeaders`);
  - make a new key usable at once: new subscription keys took 2–15 seconds to propagate, so the
    mint carries `readyAt` (§8.8.1);
  - keep a key only as a hash: subscription keys stay retrievable through the product's management
    interface, which §8.8.1 allows only under the conditions it states for such a component;
  - count a limit per registration: *docs:* its counters are per gateway instance, and its monthly
    token quota answers `403`, which the control plane must configure into the answer §9.7 requires;
  - echo the caller's `model` in answers without buffering them, and not at all on streams (§9.4).

Start with (a); it needs nothing from the upstream but one credential. Move to (b) or (c) when the
extra hop or the duplicated parsing has a measurable cost, and only toward upstreams that meet the
conditions above.

---

## 5. Common Rules

### 5.1 Transport

All surfaces MUST be served over HTTPS, except when the platform URL's host is a loopback address
(`localhost`, `127.0.0.0/8`, `::1`), where `http` MAY be used. Clients MUST refuse `http` for any
other host.

### 5.2 Same-origin rule

The control-plane base, the data-plane bases, the token-exchange endpoint and any brokered sign-in
endpoints MUST be same-origin with the platform URL. So MUST every agent-setup URL be (§8.22, added
after Draft 3). A platform whose components run on other hosts
MUST reverse-proxy these paths from its platform URL. Routing to different backends per application
or business unit is done **by credential, not by path**.

**Platform components and upstreams.** Whatever answers at the platform URL is a platform component
(§2.3), and so is every service behind it that the control plane configures and that refuses
requests on the platform's state. The requirements of §8.8, §8.10 and §9 apply to what a caller observes at
the platform URL, whichever component produces it. An upstream is a model service or tool server beyond the platform
components (§2.3). A platform key MUST NOT be sent to an upstream [D9.2-6]; it MAY be seen by any platform
component. A platform MUST NOT hand a client a credential that an upstream issued and accepts
directly (a *native* upstream key) *(audit)*: a client holding one could reach the upstream past the
grant, the limits, the kill switch and the attribution (§17; Appendix A, issue 28).

### 5.3 Versioning and extensibility

- The contract identifier is `ai-platform/1`. A change that alters the meaning of an existing member
  requires a new major version. Clients MUST refuse a discovery document whose contract major they
  do not implement.
- Receivers MUST ignore unknown JSON members.
- Requests to L2 MAY carry implementation-specific data in an `extensions` object whose member names
  are namespaced with a reverse-DNS or dotted prefix (`"tangkraft.costCentre"`). A platform MUST NOT
  require an extension member to grant a request that would otherwise be granted.
- Additions within `ai-platform/1` are optional members and optional paths. Draft 2 adds the
  discovery member `toolCatalog` and gives `inference.mcp`, reserved in Draft 1, an object value
  (§6.3). A client written against Draft 1 ignores both under the rule above, and no existing member
  changes meaning, so neither needs a new contract identifier.
- Draft 3 adds optional members (`inference.openai.keyHeaders`, `inference.anthropic.keyHeaders`,
  `controlPlane.registrationDelete`, the catalogue members `translated`, `zeroRetention` and
  `noTraining`, the mint member `readyAt`, the usage members `completeThrough` and
  `unmeteredRequests`), new data-plane error codes, and new requirements on platforms and clients.
  No member changes its wire type, but three things a Draft 2 client may have relied on change:
  - `inference.anthropic` and its `baseUrl`, which Draft 2 required at every level, are now present
    only when `anthropic.messages` is in `models.protocols` (§6.3). A client that validates Draft 2's
    required members rejects a valid Draft 3 document without Messages; a client that follows
    `models.protocols`, as Draft 2 already advised, is unaffected.
  - The geography value `global` in a model's `geography` or in the served-geography header is now
    read as `unknown` (§12.1). Both are within only a boundary that contains `global`, so every
    grant stays the same.
  - The grant's `inference` echo lists `anthropic` only when a granted model role speaks Messages
    (§8.7).

  A client MUST treat an L3 error code it does not know by its HTTP status.
- Added after Draft 3: the optional discovery member `agentSetup` and the optional paths it leads to
  (§8.22). A client written against Draft 3 ignores the member.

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
| `managedBy` | string or null | no | With `managed_elsewhere` (§8.19): the manager that owns the entry |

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
    "mcp": {
      "url": "https://ai.tangkraft.test/mcp",
      "transport": "streamable-http",
      "serverName": "platform",
      "credentials": ["key", "bearer"]
    }
  },
  "toolCatalog": {
    "url": "https://ai.tangkraft.test/api/v1/catalog",
    "kinds": ["connector"],
    "features": ["claimMembers", "workloadMembers", "askPolicy", "accessRequests", "activity", "managedBy"],
    "claims": ["roles"],
    "sourceTypes": ["mcp"]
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
  "callerContext": { "headerPrefix": "ai-platform-" },
  "agentSetup": { "url": "https://ai.tangkraft.test/.well-known/agent-setup" }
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
| `controlPlane.registrationDelete` | boolean | no | `true` when the platform offers `DELETE …/stages/{s}` (§8.21). Absent means `false` |
| `inference.openai.baseUrl` | URI | all | Echo of the fixed path `{platform}/openai/v1` (§9.1). It **includes** the version segment, because OpenAI SDKs append only the operation path. Clients MAY derive it without discovery |
| `inference.anthropic` | object | when `anthropic.messages` is in `models.protocols` | Present if and only if `anthropic.messages` is in `models.protocols` [D6.3-1]. A client decides whether Messages is served from `models.protocols` and the catalogue (§8.3), never from the presence of this member alone |
| `inference.anthropic.baseUrl` | URI | with `inference.anthropic` | Echo of the fixed path `{platform}/anthropic` (§9.1). It **excludes** the version segment, because Anthropic SDKs and Claude Code append `/v1/messages` themselves |
| `inference.openai.keyHeaders`, `inference.anthropic.keyHeaders` | array | no | Per-surface override of `credentials.keyHeaders`, for an origin that accepts different header names on different surfaces. When present it MUST list exactly the header names that surface accepts [D9.2-5] |
| `inference.mcp` | object or null | no | The MCP surface (§9.9). `null` or absent when the platform governs no tools. Present together with `toolCatalog`: both or neither |
| `inference.mcp.url` | URI | with `mcp` | MUST be `{platform}/mcp` |
| `inference.mcp.transport` | string | with `mcp` | `streamable-http` |
| `inference.mcp.serverName` | string | with `mcp` | The name an MCP host SHOULD give this server in its own configuration. It MUST differ from the name of any other MCP server the platform advertises, so a host can configure both side by side |
| `inference.mcp.credentials` | array | with `mcp` | Credentials `/mcp` accepts: `key` (an L3 key, §9.2) and `bearer` (a person token, §9.9.1). The value `workload` is reserved (Appendix A, issue 25) |
| `inference.mcp.resourceMetadata` | URI | no | Present only with the feature `mcpOAuth`: the OAuth protected-resource metadata of `/mcp` [RFC9728] (§9.9.1) |
| `toolCatalog` | object | no | Present when the platform governs tools (§8.14–§8.20) |
| `toolCatalog.url` | URI | with `toolCatalog` | MUST be `{cp}/catalog` |
| `toolCatalog.kinds` | array | with `toolCatalog` | Catalog entry kinds served (§19.10) |
| `toolCatalog.features` | array | with `toolCatalog` | Parts of governed tools the platform offers (§19.12). A client MUST NOT call or offer a part whose feature is absent |
| `toolCatalog.claims` | array | with `toolCatalog` | Claim names that membership rules may use (§8.14.2). MUST list only claims the platform actually receives from its identity provider |
| `toolCatalog.sourceTypes` | array | with `toolCatalog` | Values a connector's `source.type` may take (§19.13) |
| `credentials.keyPrefix` | string or null | all | Prefix of platform keys; null when keys carry no prefix |
| `credentials.keyHeaders` | array | all | Lower-case header names accepted on L3 (§9.2). It MUST list exactly the header names that every L3 surface without its own `keyHeaders` accepts, no more [D9.2-5]. An origin that accepts only one header name lists only that one |
| `credentials.workload` | object or null | no | Audience and issuers for workload tokens on L3 |
| `credentials.vaultWriter` | object or null | no | The principal the platform uses to write keys into a workload's secret store (§8.13). The name is historical; the store need not be a key vault |
| `models.catalog` | URI | platform-lite, platform | L2 catalogue (§8.3) |
| `models.catalogEtag` | string | no | Current catalogue entity tag |
| `models.wellKnownRoles` | array | platform-lite, platform | Model roles every project resolves by default |
| `models.protocols` | array | all | Protocol identifiers served (§19.5). Where the platform has a catalogue (§8.3), it MUST be exactly the union of the catalogue's `protocols` [D6.3-2] |
| `dataBoundary.max` | array | all | The widest boundary any registration can be granted |
| `dataBoundary.dataPlane`, `.dataPlaneAttestation` | | all | Where the platform's own data plane runs (§12.4) |
| `dataBoundary.servedGeographyHeader` | string | all | Response header carrying served geography (§9.6) |
| `callerContext.headerPrefix` | string | all | Prefix of caller-context headers (§9.5) |
| `agentSetup` | object | no | Added after Draft 3. Present when the platform also serves the Agent Setup Protocol (§8.22). Only at level `platform` |
| `agentSetup.url` | URI | with `agentSetup` | MUST be `{platform}/.well-known/agent-setup` |

**Capabilities, not versions.** `toolCatalog.features`, `kinds`, `claims` and `sourceTypes` exist so
that a client adapts to what this platform can do rather than to which draft it implements. A
portal that finds no `workloadMembers` does not offer workload members; an agent that finds no
`accessRequests` does not offer to request a tool. A platform that governs tools SHOULD make sure
that `toolCatalog` and `inference.mcp` are present whenever it can serve them, for example by
establishing its tool-catalog capabilities before it answers the first discovery request, so that
a configured catalog is not silently absent. A client that relies on governed tools and finds them
absent should treat that as an error rather than as a platform without tools.

### 6.4 Origin rules

Discovery is fetched anonymously from a URL that configuration can change (a file in a cloned
repository, an environment variable, a typo). Nothing in it is trusted beyond its origin. A client:

1. MUST refuse a document whose `platform.id` is not the canonical form of the origin it fetched.
2. MUST key every cache of tokens and keys on that fetched origin, never on a value the document
   states. A spoofed document therefore cannot pick up a cached login for another platform.
3. MUST refuse a document in which `controlPlane.url`, an inference base, `inference.mcp.url`,
   `toolCatalog.url`, a brokered endpoint, `auth.tokenExchange.endpoint` or, for a client that uses
   it, `agentSetup.url` (added after Draft 3) is not same-origin with the platform URL.
4. When `auth.brokered` is false or absent, MUST obtain the device-authorization and token
   endpoints from the issuer's own metadata, `{auth.issuer}/.well-known/openid-configuration`
   [OIDC.Discovery] or the RFC 8414 equivalent [RFC8414], and MUST ignore any such endpoints in the
   discovery document. For the authorization code grant of §7.1, and the refresh tokens it returns,
   this holds whatever `auth.brokered` says (added after Draft 3).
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

*Added after Draft 3.* Where the platform advertises `agentSetup` (§8.22), a client that can open a
browser MAY instead use the authorization code grant with PKCE [RFC7636] at `auth.issuer`, with the
same client id and scope and a loopback redirect URI from the agent-setup service document. The
endpoints, also for refreshing, come from the issuer's own metadata even when `auth.brokered` is
`true`: a broker offers no such grant. The client MUST refuse an authorization response whose `iss`
[RFC9207] is not `auth.issuer`. It accepts one without `iss`, unless the issuer's metadata has
`authorization_response_iss_parameter_supported: true`; then it MUST refuse that one too. It SHOULD
tell the person, before it opens the browser, that no page asking them to confirm a device code
should appear, and to close it if one does (§17). The device grant remains the one every `platform`
platform offers.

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

**Governed tools.** Writing catalog entries, groups and catalog grants (§8.14–§8.17) requires
`admin`. Deciding an access request (§8.18) or a tool approval (§8.20) is allowed at `develop`
scope for a person who is an **owner** of the entry or group concerned, and for an administrator.
This is not approval in the sense of the table above: an owner decision only widens access to
something that owner already answers for, it never touches a registration, a key or a deployer
binding, it is recorded in tool activity (§14.3), and an administrator can remove the owner. An
owner never decides their own access request, and nobody, administrators included, approves their
own held call. The reasoning is
in §17 (*Owners decide at develop scope*).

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
| 8.21 | DELETE | `/projects/{p}/apps/{a}/stages/{s}` | owner, admin | Remove a registration (RECOMMENDED) |
| 14.2 | GET | `/usage` | develop (own), admin | Token usage |

Governed tools (OPTIONAL, advertised by `toolCatalog`, §6.3). "Owner" in these rows means an owner
of the entry or group concerned (§8.14.1):

| # | Method | Path | Scope | Purpose |
| --- | --- | --- | --- | --- |
| 8.14 | GET | `/groups` | develop | All groups; `?member=me` for the caller's own, with how they matched |
| 8.14 | GET | `/groups/{g}` | develop | One group |
| 8.14 | PUT | `/groups/{g}` | admin | Create or replace a group (declarative) |
| 8.14 | DELETE | `/groups/{g}` | admin | Delete a group and its catalog grants |
| 8.17 | GET | `/groups/{g}/grants` | develop | The group's catalog grants, declared and requested |
| 8.17 | GET | `/groups/{g}/grants/connectors/{c}` | develop | One catalog grant |
| 8.17 | PUT | `/groups/{g}/grants/connectors/{c}` | admin | Create or replace a catalog grant |
| 8.17 | DELETE | `/groups/{g}/grants/connectors/{c}` | admin | Remove a catalog grant |
| 8.15 | GET | `/catalog` | develop | Every catalog entry, with the caller's access |
| 8.15 | GET | `/catalog/connectors/{c}` | develop | One connector |
| 8.16 | PUT | `/catalog/connectors/{c}` | admin | Create or replace a connector (declarative) |
| 8.16 | DELETE | `/catalog/connectors/{c}` | admin | Delete a connector and every grant on it |
| 8.16 | POST | `/catalog/connectors/{c}/refresh` | admin | Re-read the upstream's tools now |
| 8.18 | POST | `/access-requests` | develop | Request a catalog grant or a membership |
| 8.18 | GET | `/access-requests` | develop | Own requests and those the caller may decide |
| 8.18 | GET | `/access-requests/{id}` | develop (requester or decider) | One request |
| 8.18 | POST | `/access-requests/{id}/decide` | admin, or develop for an owner; `withdraw` only by the requester | Approve, deny or withdraw |
| 8.18 | POST | `/access-requests/{id}/revoke` | admin, or develop for a decider | Withdraw approved access |
| 8.20 | GET | `/tool-approvals` | develop | Own held calls and those the caller may decide |
| 8.20 | GET | `/tool-approvals/{id}` | develop (caller or decider) | One held call |
| 8.20 | POST | `/tool-approvals/{id}/decide` | admin, or develop for a connector owner; never the held caller | Approve or deny |
| 14.3 | GET | `/tool-activity` | develop (own; owners: their entries and groups), admin (all) | Recorded tool calls and catalog changes |

"Owner" in the first table means the person or deployer binding that owns the app record (§8.6),
or a project owner.

Response bodies are kept to the smallest shape that serves the flows in §4.

List endpoints in this version return complete lists; there is no pagination except on `/usage`
(§14.2) and `/tool-activity` (§14.3).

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
    { "id": "chat-eu", "family": "example-chat-1", "kinds": ["chat"],
      "protocols": ["openai.chat", "openai.responses"],
      "geography": ["SE"], "attestation": "discovered",
      "zeroRetention": true, "noTraining": true,
      "pins": ["chat-eu@2026-12"], "deprecatedAfter": null },
    { "id": "code-eu", "family": "example-code-1", "kinds": ["chat"],
      "protocols": ["openai.chat", "anthropic.messages"], "translated": ["openai.chat"],
      "geography": ["DE"], "attestation": "declared", "pins": [], "deprecatedAfter": null },
    { "id": "embed-eu", "family": "example-embed-1", "kinds": ["embedding"],
      "protocols": ["openai.embeddings"],
      "geography": ["DE"], "attestation": "declared", "pins": [], "deprecatedAfter": "2027-06-30" },
    { "id": "chat-global", "family": "example-chat-2", "kinds": ["chat"],
      "protocols": ["openai.chat"],
      "geography": ["unknown"], "attestation": "declared", "pins": [], "deprecatedAfter": null }
  ]
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `id` | string | Platform-model name |
| `family` | string | Informative family hint used for `prefer` (§10.2). Not an upstream identifier |
| `kinds` | array | `chat`, `embedding`, … (§19.6) |
| `protocols` | array | Protocol identifiers (§19.5) the model can be reached over |
| `translated` | array | OPTIONAL. The protocols in `protocols` over which the model is reached through translation by a platform component rather than natively (§10.3). Absent or empty: every listed protocol is native |
| `geography` | array | Where requests to this model are processed, as the platform enforces it on every request (§12.3); `["unknown"]` when nothing is pinned |
| `attestation` | string | §12.2 |
| `zeroRetention`, `noTraining` | boolean | OPTIONAL. The upstream keeps no prompt or completion after answering; the upstream does not use them for training. Published only under the conditions of §12.5 |
| `pins` | array | Pinned names that currently resolve to the same upstream. A pin drops out of this list when the unpinned name moves, although it still resolves (Appendix A, issue 39) |
| `deprecatedAfter` | date or null | After this date the model MAY be withdrawn. The platform SHOULD set it from the upstream's own lifecycle data where the upstream publishes any (§10.5) |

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
    { "name": "chat",  "kind": "chat", "protocols": ["openai.responses"], "prefer": ["example-chat-1"] },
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
| `requestedLimits` | object | no | Self-limits `tokensPerMinute`, `tokensPerMonth`, `requestsPerMinute`, and the limits a protocol definition names (§9.12, added after Draft 3). Enforced as the minimum of request and policy; never raises policy |
| `recording` | boolean | no | `true` only for a recording client (§13). Default `false` |
| `context` | object | no | String key/value pairs bound to every credential of this registration and sent to platform components and replay platforms as §9.5 describes. It reaches another upstream only where the operator has configured that upstream to receive caller context |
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
    "openai": "https://ai.tangkraft.test/openai/v1"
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
| `limits` | object | What a platform component enforces (§9.7, grant rule 6). Upstream spend caps never count as enforcement |
| `credentialKinds` | array | `key`, `workload` |
| `pendingRevision` | object or null | A widening request awaiting approval (below) |
| `suspended` | boolean | Kill switch state (§8.10) |
| `inference` | object | Echo of the fixed paths, informational. `anthropic` is listed if and only if a granted model role's platform model speaks `anthropic.messages`, and `openai` if and only if one speaks an `openai.*` protocol [D6.3-1] |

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
   example an EU boundary on a model role that only a model of `unknown` geography serves, or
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
6. **Limits are truthful.** Every member of the grant's `limits` MUST be enforced by a platform
   component, with the answer §9.7 prescribes and within the overshoot bound of §9.7 [D9.7-1,
   D9.7-4, D9.7-7]. A requested limit the platform does not enforce MUST be left out of `limits`
   with the reason `limits.unsupported`; it MUST NOT be reported as granted, nor with another reason
   code. An upstream's own spend cap or budget, including one held on an upstream credential kept
   for this registration, runs on the upstream's billing, which lags, and is a backstop, never the
   enforcement of a grant's limit. When the upstream throttles the
   operator's account as a whole, so that other registrations share the upstream's capacity, the
   grant SHOULD carry the reason `limits.upstream-shared`: its limits are ceilings, not
   reservations, and `429 upstream_rate_limited` (§9.7) can come before they are reached.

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
  "expiresAt": "2027-03-07T10:02:11Z",
  "readyAt": null
}
```

`readyAt` (timestamp or null, OPTIONAL): the time by which the key is usable on L3, when it was not
yet usable at the moment of the response; null or absent when it is usable already.

Rules:

- The **holder is derived from the caller**, never chosen by it. A person with a develop token at a
  stage with `developerKeys: true` receives a developer key (`holder: "developer"`, `developer`
  set to the person's username). A deployer receives a deployment key (`holder: "workload"`).
- A person with only a develop token at a stage without `developerKeys` gets `403 stage_mismatch`.
  Developer keys never work on `test` or `prod`, and deployment keys never carry a person.
- The `key` value is returned **once**. Every platform component that stores the platform key MUST
  store only a hash of it *(audit)*, with one exception: an API-management product used as the
  origin (§4.7 (c)) that keeps its keys retrievable MAY hold the platform key in that form, only if
  the key can be retrieved solely through management access that the platform's control plane holds
  and every retrieval is logged *(audit)* (Appendix A, issue 40).
- **Upstream credentials per platform key.** Where a platform component keeps an upstream credential
  for each platform key (topology (b) or (c), §4.7), that credential is not the platform key and the
  hash rule does not apply to it. It MUST be either derived from a secret of the platform, so that
  it can be produced again, or stored encrypted *(audit)*. The platform refuses a revoked or expired
  key itself before any upstream (§8.10); in addition, when the key is revoked the platform SHOULD
  delete or deactivate its upstream credential within the bound of §8.10 [D9.8-15], and after
  revocation or expiry it MUST do so at the latest at its next reconciliation with the upstream
  *(audit)*. Suspension is enforced by the platform (§8.10) and need not touch it, because some upstreams
  cannot pause a credential and a deleted one cannot be resumed. A platform component that holds only a hash cannot restore a lost key: the key is
  minted again.
- **Upstream credential quotas.** Some upstreams allow an account only a few credentials (20 has
  been measured). A platform that creates an upstream credential per platform key SHOULD cap the
  live keys per registration and per developer, answering a mint over the cap with
  `429 too_many_credentials`, and SHOULD prefer one upstream credential per registration where the
  upstream's quota is small; otherwise anyone allowed to mint can exhaust the quota for every other
  registration (§17).
- **When a key is usable.** A mint SHOULD answer only once the key is usable on every L3 surface. A
  platform that cannot wait (an API-management product whose new keys take seconds to propagate, or
  a platform that creates upstream credentials in a reconciliation loop) MUST send `readyAt`, and the
  key MUST be usable on L3 from that time on [D9.8-14]; `readyAt` SHOULD be no more than 30 seconds
  after the response (2–15 seconds has been measured on one API-management product). Before
  `readyAt` the platform SHOULD answer the key with `503 credential_not_ready` and `Retry-After`; a
  component that checks keys before it can tell an unknown key from a pending one MAY answer
  `401 invalid_credential` until then. Because the workload that would see that `401` never sees
  `readyAt`, the duty to wait lies with the client that minted: a deploying client MUST NOT start a
  workload with the key, nor commit it, before `readyAt` (§8.9), and a developer tool waits until
  `readyAt` before it hands the key to a process.
- **A key that cannot be delivered is not minted.** When a platform component that must hold the key,
  or an upstream credential for it at an upstream the registration's grant resolves to, cannot be
  reached or refuses to create it, so that the key would never become usable, the mint MUST fail
  rather than answer `201` [D9.8-16]: `502 upstream_unavailable`, or `503 upstream_capacity_exhausted`
  with `Retry-After` when the upstream has run out of credentials it allows the operator to create.
  An upstream the grant does not resolve to never fails a mint. A platform that will create the
  credential later, in a reconciliation it can complete, answers `201` with `readyAt` instead.
  Neither failure counts against the caller. The same holds for `resume` (§8.10).
- `state` is `staged` for a deployment key and `live` for a developer key. A staged key is valid on
  L3 from `readyAt` or at once (subject to approval); the commit marks it live and revokes the key it
  `replaces`, if any. A deployer never revokes a running workload's key before its own deploy
  succeeded.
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

`204 No Content`. Revocation MUST take effect on L3 within the bound in §8.10 [D9.8-5], enforced as
§8.10 describes. Revoking a developer key and minting a new one is how a developer rotates (§4.5).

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
starts the workload with that credential, and MUST NOT start the workload with it or commit it
before the credential's `readyAt`, when the mint carried one (§8.8.1). It MUST deliver the key to the target's secret store, not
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

**Resume.** A platform whose suspension deleted upstream credentials (§8.8.1) recreates them on
`resume`. If it cannot, `resume` MUST fail with `502 upstream_unavailable` or
`503 upstream_capacity_exhausted` (with `Retry-After`) and the registration MUST stay suspended,
rather than answer `200` for a registration every request of which would then fail.

**Kill switch.** `suspend` stops **every** credential of the registration (keys, exchanged keys,
workload tokens via their bindings, secret-store keys). The platform MUST check registration state
on every L3 request and MUST NOT serve a suspended registration more than **10 seconds** after the
suspend call returned; it SHOULD do so within 5 seconds [D9.8-4]. Removing a role assignment or group
membership at the identity provider is not revocation; suspension is.

**Where it is enforced.** Suspension and revocation MUST be enforced by a platform component: a
request with a suspended registration's credential or a revoked key MUST be refused before it
reaches an upstream [D9.8-15]. Deleting or deactivating an upstream credential MAY be added as
defence in depth, but MUST NOT be the only mechanism, because upstreams differ in what they can do
and how fast: some cannot pause a credential at all and can only delete it, and a change to an
upstream credential's model scope has been measured taking more than a minute to reach credentials
that already existed.

*Informative.* A platform component that runs as several instances and caches key lookups meets the
bound only if revocation and suspension invalidate that cache on every instance, or if the cache
lives shorter than the bound. A cache lifetime of 60 seconds, a common default, does not.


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

### 8.14 Groups and membership (OPTIONAL)

**Why groups, and only groups.** Every grant of a tool to an individual is a decision that outlives
its reason: people change jobs, and the grants stay. The protocol therefore grants tools to
**groups only**, never to a person, so that a platform team has to say *which role* needs a tool,
and access follows the role when people move. A group can name people explicitly, but it does so
visibly, as a group with people in it. The same groups hold workloads, so an application and the
people who work beside it can be given the same tools by one decision.

Groups, catalog entries and catalog grants are managed through the control plane like everything
else. The platform team's own configuration, a portal, a command-line tool and an agent are all
clients of the same paths; entries written from configuration carry a manager (§8.19) so that
other clients show them read-only. The rules every governed-tool resource shares (identifiers,
declarative writes, entity tags and managers) are in §8.19.

These paths exist only when discovery has `toolCatalog` (§6.3). A platform without it answers them
with `404`.

#### 8.14.1 The group resource

```
PUT /api/v1/groups/service-team
```

```json
{
  "displayName": "Service team",
  "description": "Field and after-sales service.",
  "owners": ["anders.berg@tangkraft.test"],
  "ownerGroups": ["platform-admins"],
  "members": {
    "people":    ["sara.holt@tangkraft.test"],
    "claims":    [ { "claim": "roles", "value": "Tangkraft.Service" } ],
    "workloads": [ { "project": "kundeservice", "app": "ticket-worker", "stage": "prod" },
                   { "project": "udvikling", "app": "coding-agent", "stage": "dev", "holder": "developer" } ]
  },
  "managedBy": "code:tangkraft-platform",
  "extensions": {}
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `displayName`, `description` | string | Display |
| `owners` | array of usernames | People who may decide membership requests for this group (§8.18) and see its activity (§14.3) |
| `ownerGroups` | array of group ids | Groups whose effective members are owners too. RECOMMENDED over `owners`, so that the right to decide follows roles just as access does. Evaluated one level deep: an owner group's own `ownerGroups` are not followed. An id that does not match the identifier pattern (§8.19) is `422 invalid_request`; an id that names no group is accepted and makes no one an owner until a group of that id exists |
| `members.people` | array of usernames | Explicit people, compared case-insensitively |
| `members.claims` | array of `{claim, value}` | Identity-provider claim values (§8.14.2) |
| `members.workloads` | array of selectors | Registrations whose credentials are members (§8.14.2) |
| `managedBy` | string or null | §8.19 |
| `extensions` | object | §5.3 |

Owning a group gives no access by itself. Every array is optional and defaults to empty; a group
with no members is valid.

`ownerGroups` may name a group that does not exist yet, as a workload selector may name a project
that does not exist yet (§8.14.2), so that a configuration can be applied in one pass on an empty
platform: a connector or a group can name an owner group declared later in the same configuration,
and two groups can name each other. Deleting a group leaves every `ownerGroups` that names it as
written; the id then makes no one an owner, and a group later created with the same id makes its
members owners again. Only administrators create groups (§7.5), so that id cannot be claimed by
anyone else.

The response (`201 Created` with `Location`, or `200 OK`) is the group in normal form (§8.19) with
the common read members and, when access requests have added members, `approvedMembers`:
`[{"request": "tar_…", "username": "…"}]` (§8.18). `DELETE` removes the group and every catalog
grant it holds; pending access requests naming it become `withdrawn`, approved ones are revoked.

#### 8.14.2 Membership evaluation

A principal (§9.9.2) is a member of a group when any of these matches:

1. **Person.** The person's username equals an entry of `members.people`, compared
   case-insensitively.
2. **Claim.** The person's claim named `claim` equals `value` (a string claim) or contains `value`
   (an array claim). The comparison is exact and case-sensitive. This is how a platform maps the
   roles and groups an organisation already maintains in its identity provider, for example app role
   assignments or group ids.
3. **Workload.** The caller's credential belongs to a registration `(project, app, stage)` that the
   selector matches, held by a matching holder. `project` is required; `app` and `stage` are
   optional, and absent or `"*"` matches any. `holder` is `deployment` (the default), `developer`
   or `*`: a deployment key (credential `holder` `workload`, §8.8.1) or an exchanged key matches
   `deployment`; a developer key matches only a selector whose `holder` is `developer` or `*`.
   (Workload tokens are not accepted on `/mcp` in this version, §9.2.)
4. **Request.** An approved, unrevoked `membership` access request for this person and this group
   (§8.18).

Rules:

- A claim rule's `claim` MUST be one of `toolCatalog.claims`; otherwise the platform refuses the
  write with `422 claim_not_allowed`. The platform MUST also refuse, with the same code, a claim
  that identifies one individual, whatever its configuration says: at least `sub`, `oid`,
  `preferred_username`, `upn`, `email`, `name`, `unique_name`, `appid`, `azp`, `client_id`, `iss`
  and `aud`. Individuals are named through `members.people`, where they are visible as such; a
  claim rule on an identity claim would be a grant to a person in disguise.
- A rule of a kind whose feature is absent from `toolCatalog.features` (`claimMembers`,
  `workloadMembers`, §19.12) is refused with `422 member_kind_unsupported`.
- A workload selector whose `holder` is `developer` or `*` SHOULD name both `app` and `stage`.
  Otherwise every member of the project who registers an app at a stage with developer keys gets
  the group's tools through their own developer key.
- A selector MAY name a project that does not exist yet, so that declarations can precede the
  projects they describe (Appendix A, issue 27).
- A person's effective groups and a workload's effective groups are combined as described in
  §9.9.2.
- **Group overage.** Some identity providers leave a group claim out of a token when the person
  has too many groups, and signal that instead (for example `_claim_names` naming `groups`, or
  `hasgroups: true`). The platform then records no value for that claim for that person, so rules
  on it do not match, and records a `claims.overage` activity item (§14.3) so that an administrator
  can see why. A platform MAY resolve the groups itself before evaluating rules.
- Removing a person at the identity provider is not revocation (as in §8.10). A developer key keeps
  the claims last observed for its person (§9.9.2) until it expires.
- Rules on `members.people` match the username, which an identity provider may reassign.
  Platforms SHOULD record the subject (`sub` and issuer) matched for each listed username and show
  it to administrators, so a reused username can be noticed.

#### 8.14.3 GET /groups?member=me

`GET /groups` returns `{"groups": [ … ]}`, every group, sorted by id. With `?member=me` it returns
only the caller's effective groups, each with `matchedBy`, so that every path by which a person
reaches tools is visible to that person:

```json
{ "groups": [
  { "id": "service-team", "displayName": "Service team", "…": "…",
    "matchedBy": [
      { "kind": "claim", "claim": "roles", "value": "Tangkraft.Service" },
      { "kind": "workload", "project": "udvikling", "app": "coding-agent", "stage": "dev", "holder": "developer" }
    ] }
] }
```

`kind` is `person`, `claim`, `request` (an approved membership request) or `workload`. A
`workload` item appears when a selector with `holder` `developer` or `*` matches one of the
caller's own live developer keys.

### 8.15 The tool catalog: list and get (OPTIONAL)

The catalog is the discovery surface for tools: it is where a person sees what exists, what they
already have, and what they could ask for. Every develop caller therefore sees every entry; access
is decided by grants, not by hiding entries.

```
GET /api/v1/catalog
```

```json
{ "entries": [
  { "kind": "connector", "id": "field-service", "displayName": "Field service",
    "description": "Installed base and service orders.", "status": "ready",
    "owners": ["anders.berg@tangkraft.test"], "ownerGroups": [], "managedBy": "code:tangkraft-platform",
    "toolStates": [
      { "name": "list_service_orders", "exposedName": "field-service_list_service_orders",
        "title": "List service orders", "description": "…", "state": "active", "policy": "direct",
        "access": "granted", "readOnly": true },
      { "name": "create_service_order", "exposedName": "field-service_create_service_order",
        "description": "…", "state": "active", "policy": "ask", "access": "granted", "readOnly": false },
      { "name": "list_spare_parts", "exposedName": "field-service_list_spare_parts",
        "description": "…", "state": "active", "policy": "direct", "access": "requestable", "readOnly": true }
    ],
    "access": "partial", "grantedTo": ["service-team"], "etag": "\"r-4\"", "revision": 4, "…": "…" }
] }
```

| Member | Meaning |
| --- | --- |
| `kind`, `id` | The entry's identity. This version defines the kind `connector` (§19.10) |
| `status` | For a connector: `ready`, `unreachable` or `disabled` (§8.16.2) |
| `toolStates[]` | The derived per-tool view. Non-owners see `active` tools only; administrators and owners also see `discovered` and `missing` ones (§8.16.1) |
| `toolStates[].name`, `.exposedName` | The upstream tool name and the exposed tool name (§9.9.3) |
| `toolStates[].policy` | `direct` or `ask` (§19.15) |
| `toolStates[].access` | For the caller: `granted` (one of their effective groups holds it), `requestable` (not granted, and access requests are offered), `none` |
| `toolStates[].readOnly` | The upstream's read-only hint; `false` when absent |
| `access` | For the caller: `granted` (every active tool), `partial`, `requestable` or `none` |
| `grantedTo` | Group ids holding a catalog grant on the entry. Shown to administrators and owners only |

`?kind=connector` filters by kind. `?granted=true` keeps only entries the caller has access to,
with only their granted tools.

`GET /catalog/connectors/{c}` returns one entry in the same shape and, for administrators and
owners, the declared members exactly as `PUT` takes them (§8.16), so that a client can read,
edit and write back a connector without translating it (§8.19). Secrets are never echoed. For
administrators each `toolStates[]` item also carries the upstream's `inputSchema`.

### 8.16 Connectors (OPTIONAL)

A connector is how a tool server becomes part of the platform. Publishing is deliberately a
sequence of separate decisions: **add** the connector, **activate** the tools that may be
published, choose each tool's **policy**, and only then **grant** tools to groups (§8.17). A tool
the upstream offers is never published merely because the upstream offers it.

```
PUT /api/v1/catalog/connectors/field-service
```

```json
{
  "displayName": "Field service",
  "description": "Installed base and service orders.",
  "owners": ["anders.berg@tangkraft.test"],
  "ownerGroups": [],
  "source": { "type": "mcp", "url": "https://tools.tangkraft.test/field-service/mcp" },
  "tools": {
    "*":                    { "active": true,  "policy": "direct" },
    "create_service_order": { "active": true,  "policy": "ask" },
    "delete_service_order": { "active": false }
  },
  "newTools": "discovered",
  "enabled": true,
  "managedBy": "code:tangkraft-platform"
}
```

| Member | Type | Meaning |
| --- | --- | --- |
| `displayName`, `description` | string | Display |
| `owners`, `ownerGroups` | arrays | As for groups (§8.14.1). Owners decide access requests for this entry (§8.18) and approve its held calls (§8.20) |
| `source` | object | Where the tools come from. `source.type` MUST be one of `toolCatalog.sourceTypes` (§19.13), else `422 source_type_unsupported`. Every other member is implementation-defined (§1.3); a platform MUST NOT echo secret values from it |
| `tools` | object | Map from **upstream** tool name to `{active, policy}`: the declared activation. `active` defaults to `false`, `policy` to `direct` |
| `newTools` | string | What happens to tools the upstream adds later: `discovered` (default) or `active` (§8.16.1) |
| `enabled` | boolean | `false` takes every tool of the connector off `/mcp` without deleting anything. Default `true` |
| `managedBy`, `extensions` | | §8.19, §5.3 |

Naming a tool the upstream does not have (yet) is allowed; it is `missing` until it appears. On
`PUT` the platform reads the upstream's tool list before it answers, with a bounded timeout; an
unreachable upstream does not fail the `PUT`, it is stored with `status: "unreachable"`. `DELETE`
removes the connector and every catalog grant on it, and revokes approved access requests that
named it.

#### 8.16.1 Activation and the snapshot

The key `"*"` applies to the tools that the declaration does not name, but **only to the tools the
upstream listed when the declared state was created or last changed** (the snapshot). This is what
keeps an upstream from publishing through the platform: a tool the upstream adds later is handled by
`newTools`:

- `discovered` (default): the new tool stays `discovered` until a `PUT` names it, or changes the
  declared state and so takes a new snapshot. Nothing is published without an administrator's step.
- `active`: the new tool becomes `active` on the next refresh, with policy `ask`, or with the `"*"`
  policy when the upstream marks it read-only.

The snapshot is taken at the first successful read of the upstream after the declared state was
created or changed; while the upstream is unreachable it stays pending. A `PUT` that changes nothing
(§8.19) takes no new snapshot, so a declarer that re-applies the same configuration activates
nothing new.

A tool is in exactly one state:

| State | Meaning |
| --- | --- |
| `active` | Published. Listed on `/mcp` to callers it is granted to, when the connector is `ready` and enabled |
| `discovered` | The upstream has it; it is not active |
| `missing` | It is named or active, but the upstream no longer lists it |

A tool whose exposed name (§9.9.3) would not be a valid MCP tool name cannot be activated: naming
it active is refused with `422 tool_name_invalid`, and activation through `"*"` skips it and says so
in `reasons`.

#### 8.16.2 Status and refresh

A connector's `status` is `ready` when the platform's last read of the upstream's tool list
succeeded recently, `unreachable` when it did not, and `disabled` when `enabled` is `false`. The
platform re-reads every connector periodically; how often is implementation-defined.
`POST /catalog/connectors/{c}/refresh` re-reads now and answers `200` with the connector, or
`502 upstream_unavailable` (and the connector becomes `unreachable`).

### 8.17 Catalog grants (OPTIONAL)

A catalog grant gives one group tools of one catalog entry. There is one resource per
`(group, entry)`, so a configuration repository can declare each grant on its own, and an
administrator can remove one without touching the others.

```
PUT /api/v1/groups/service-team/grants/connectors/field-service
```

```json
{ "tools": ["list_installed_base", "get_machine", "list_service_orders", "create_service_order"],
  "managedBy": "code:tangkraft-platform" }
```

```json
{ "group": "service-team", "kind": "connector", "id": "field-service", "declared": true,
  "tools": ["create_service_order", "get_machine", "list_installed_base", "list_service_orders"],
  "effective": ["create_service_order", "get_machine", "list_installed_base", "list_service_orders"],
  "waiting": [], "requested": [],
  "managedBy": "code:tangkraft-platform", "etag": "\"r-1\"", "revision": 1, "…": "…" }
```

- `tools` names upstream tool names, or is `["*"]`: every **active** tool of the entry, now and
  later. Activation is where the administrator's step happens (§8.16.1), so `["*"]` never grants an
  unreviewed new tool unless the connector says `newTools: "active"`. An empty array is
  `422 invalid_request`.
- `effective` lists the granted tools that are active now; `waiting` lists granted names that are
  not (yet) active; `requested` lists tools added by approved access requests (§8.18).
- An unknown group is `404 not_found`; an unknown entry is `422 grant_target_unknown`.
- A grant takes effect, for **any** group whatever its kinds of members, on `/mcp` within
  5 seconds; removing it takes effect within the same bound.

`GET /groups/{g}/grants` returns `{"grants": [ … ]}` with one item for every entry the group has
any access to. An entry reached only through approved access requests has an item with
`"declared": false`, `"tools": null` and no `etag` or `revision`; it is a view, not a resource.
`GET …/grants/connectors/{c}` answers such a view with `200`, and a `PUT` creates the declared grant
beside the requests.

### 8.18 Access requests (OPTIONAL)

Groups-only access works only if asking is easy: a person who sees a tool they need should be able
to ask for it in the place they found it, and the people who answer for that tool should decide.
An access request is that question. It never asks for access *for a person*: it asks for a catalog
grant to a group the person is in, or for the person to join a group, so even a one-off need is
recorded against a role. Requests follow the pattern of the registration request (§8.7): the
answer carries an `approvalUrl` where a person decides, and a decision names the `revision` it was
made on (§8.10).

This section applies only when `toolCatalog.features` contains `accessRequests`; otherwise the paths
answer `404`.

```
POST /api/v1/access-requests
```

```json
{ "kind": "grant", "group": "service-team",
  "target": { "kind": "connector", "id": "field-service", "tools": ["list_spare_parts"] },
  "reason": "Service needs to check spare parts before a visit." }
```

or

```json
{ "kind": "membership", "group": "engineering", "reason": "I join the redesign of the TK-2 drive." }
```

Response `202 Accepted` with `Location`:

```json
{ "id": "tar_01JF…", "kind": "grant", "status": "pending", "group": "service-team",
  "target": { "kind": "connector", "id": "field-service", "tools": ["list_spare_parts"] },
  "requester": "sara.holt@tangkraft.test", "reason": "…", "createdAt": "2026-12-12T09:14:00Z",
  "approvalUrl": "https://home.tangkraft.test/tools/requests/tar_01JF…", "revision": 1,
  "decidedBy": null, "decidedAt": null, "note": null }
```

Rules:

- **`grant`.** The requester MUST currently be a member of `group` (`403 not_a_member`). The
  target MUST exist (`422 grant_target_unknown`) and MUST name its tools explicitly; `"*"` is
  refused with `422 invalid_request`, so a decider always sees what is being asked for. Deciders:
  administrators and owners of the target entry.
- **`membership`.** The requester MUST NOT already be a member (`409 already_member`). Deciders:
  administrators and owners of the group.
- There is at most one pending request per requester, kind, group and target; repeating it returns
  the existing request with `200`.
- Request ids are opaque strings chosen by the platform.
- **Deciding.** `POST /access-requests/{id}/decide` with
  `{"decision": "approve" | "deny", "note": "…", "revision": 1}`. `revision` is REQUIRED and MUST
  equal the request's current revision (`409 revision_changed`), so nobody approves a request that
  changed after they read it. A request that is not pending is `409 request_not_pending`. An owner
  cannot decide their own request (`403 scope_required`); an administrator can.
- **Withdrawing.** Only the requester MAY withdraw a pending request, with `"decision": "withdraw"`;
  a decider who sends it gets `403 scope_required`.
- **Approval is additive.** An approved request never edits a group or a grant. An approved `grant`
  request adds its tools to the group's access on that entry; an approved `membership` request
  makes the requester an effective member. Effective tools of a group on an entry are therefore the
  declared grant's tools together with those of its approved, unrevoked grant requests; effective
  members are the rule matches together with approved, unrevoked membership requests. Read views
  show the two apart (`requested` on grants, §8.17; `approvedMembers` on groups, §8.14.1). This is
  what lets a request widen a managed entry (§8.19) without taking it over, and why a declarer that
  re-applies its configuration never removes approved access.
- **Revoking.** `POST /access-requests/{id}/revoke` by an administrator or a decider of the request
  sets `revoked`; the access is gone on `/mcp` within 5 seconds. Deleting the group or the entry
  revokes the requests that named it.
- Status values: `pending`, `approved`, `denied`, `withdrawn`, `revoked`.

`approvalUrl` points to where a person decides, typically the platform's portal; its form is
implementation-defined. A platform without such a page MAY point it at the request's own URL.

### 8.19 Common rules: declarative writes, conditional writes and managed entries (OPTIONAL)

**Why this section exists.** A platform's tools are configured from several places at once: the
platform team keeps groups and connectors in a configuration repository and applies them on every
change ("the platform as code"), administrators adjust things in a portal, and agents and scripts
call the same paths. The protocol gives all of them **one** control plane rather than a back door
for configuration, and adds two things that make sharing it safe: writes are declarative and
idempotent, so re-applying a configuration is harmless, and an entry written from configuration
names its **manager**, so a portal shows it read-only instead of letting a person edit something
the next apply would overwrite.

These rules apply to groups (§8.14), connectors (§8.16) and catalog grants (§8.17).

**Identifiers.** Group ids and connector ids MUST match the identifier pattern of §5.4
(`422 invalid_request` otherwise). Because that pattern has no `_`, an exposed tool name splits
unambiguously (§9.9.3).

**Declarative `PUT`.** The body is the complete desired state. `201 Created` with `Location` on
create, `200 OK` on update; the response body is the resource as `GET` returns it. Every member
that `PUT` accepts is returned under the same name and in the same shape, and derived state is
returned under other names (`toolStates`, `effective`, `waiting`, `requested`, `approvedMembers`,
`status`, `access`, `grantedTo`), so `GET`, edit, `PUT` round-trips. Server-owned and derived
members sent in a body (`revision`, `etag`, `createdAt`, `updatedAt`, `createdBy` and the derived
members above) are ignored.

**Normal form.** The platform stores and returns the declared state in a normal form, and two bodies
are *the same* when their normal forms are equal as JSON values:

- usernames in `owners` and `members.people` lower-cased, de-duplicated and sorted;
- `ownerGroups` de-duplicated and sorted; `members.claims` de-duplicated and sorted by
  `(claim, value)`;
- `members.workloads` with absent `app` and `stage` written as `"*"`, absent `holder` as
  `"deployment"`, de-duplicated, sorted by `(project, app, stage, holder)`;
- connector `tools` keys kept exactly as sent (they are case-sensitive, and `"*"` is not
  expanded), each value with its defaults filled in; `newTools` and `enabled` with their defaults;
- grant `tools` de-duplicated and sorted, `["*"]` kept as is;
- absent optional strings as `null`, absent arrays as `[]`, absent `extensions` as `{}`.

A `PUT` whose body is the same as the stored state answers `200` and changes neither `revision`,
`etag` nor `updatedAt`.

**Conditional writes.** Every resource carries `etag`, `"r-<revision>"` (a strong, quoted entity
tag), in its body and in the `ETag` header of `GET` and `PUT` responses. `If-Match` on `PUT` or
`DELETE` makes the write conditional (`412 precondition_failed` on mismatch); `If-None-Match: *` on
`PUT` makes it create-only (`412` when the resource exists). Without either header the last writer
wins. List responses carry an `ETag` and honour `If-None-Match` with `304 Not Modified`.

**Managed entries.** A `PUT` body MAY carry `managedBy`, a string of at most 128 characters of the
form `<kind>:<name>` naming the declarer, such as `code:tangkraft-platform`; absent or `null` means
the entry is owned by whoever edits it through the control plane.

- On create, the stored manager is the body's.
- On a write to an existing entry, the body's `managedBy` MUST equal the stored one; otherwise the
  platform answers `409 managed_elsewhere` with the problem member `managedBy` set to the stored
  value (§5.5). A portal that never sends `managedBy` therefore cannot edit a managed entry, and a
  declarer cannot capture an entry someone created by hand.
- `DELETE` of a managed entry requires `?managedBy=<manager>` equal to the stored value, else
  `409 managed_elsewhere`.
- An administrator MAY take an entry over with `?takeOver=true` on `PUT`: the body's `managedBy`,
  possibly `null`, then replaces the stored one, and the take-over is recorded (§14.3).
- Deleting a group or a connector removes its grants whatever their managers.
- Every response echoes `managedBy`. Clients SHOULD show managed entries read-only and name the
  manager.

`managedBy` is a guard against accidental edits, not an authorization mechanism: any administrator
can send any manager string (§17).

**A declarer's pass (informative).** A declarer holding an administrator token applies its
configuration in one pass: it reads discovery and stops with an error if `toolCatalog` is absent;
it `PUT`s each connector, then each group, then each grant, all with its `managedBy`. Connectors
and groups may come in any order, because `ownerGroups` may name a group that does not exist yet
(§8.14.1); grants come last, because a grant needs its group (`404 not_found`) and its entry
(`422 grant_target_unknown`, §8.17). It then lists groups, catalog and grants and deletes, with
`?managedBy=`, every entry that carries its manager and that its configuration no longer declares,
grants first, then groups, then connectors. It
reports a `409 managed_elsewhere` and moves on instead of forcing it, retries the whole pass only on
network errors, `5xx` and `429`, and stops on any other `4xx`, because a bad declaration does not
fix itself. Seeding a demonstration or a test platform uses the same pass, not a side channel.

**Common read members.** `revision` (integer), `etag`, `createdAt`, `updatedAt`, `createdBy` (a
username or a manager) and `managedBy`.

**Lists** are wrapped objects (`{"groups": […]}`, `{"entries": […]}`, `{"grants": […]}`,
`{"accessRequests": […]}`, `{"toolApprovals": […]}`), sorted by id, never bare arrays.

### 8.20 Tool approvals (OPTIONAL)

**Why per call.** Grants already express standing access: a group either has a tool or it does
not. The policy `ask` is for tools whose individual calls matter, such as one that creates a service
order or sends something to a customer. An approval therefore covers **one call**: one caller, one
tool, one set of arguments, used once. A person who approves sees exactly what will run.

Tool approvals are created only by `/mcp` (§9.9.5), and only when `toolCatalog.features` contains
`askPolicy`.

```
GET /api/v1/tool-approvals?status=pending
```

```json
{ "toolApprovals": [ {
  "id": "ta_01JF…", "status": "pending",
  "connector": "field-service", "tool": "create_service_order",
  "exposedName": "field-service_create_service_order",
  "caller": { "person": "sara.holt@tangkraft.test",
              "workload": { "project": "udvikling", "app": "coding-agent", "stage": "dev" } },
  "argumentsDigest": "sha256:9f2c…",
  "arguments": { "serial": "TK-2231", "priority": "high", "summary": "Bearing noise on drive end" },
  "createdAt": "2026-12-12T10:01:02Z", "expiresAt": "2026-12-12T10:16:02Z",
  "approvalUrl": "https://home.tangkraft.test/tools/approvals/ta_01JF…",
  "decidedBy": null, "decidedAt": null, "note": null, "revision": 1 } ] }
```

- `argumentsDigest` binds the approval to the arguments: `sha256:` followed by the lower-case
  hexadecimal SHA-256 of the UTF-8 bytes of the JSON Canonicalization Scheme form [RFC8785] of the
  call's `arguments`; absent or `null` arguments count as `{}`.
- `arguments` holds the **full** arguments the digest binds, because a person can only approve what
  they can read. It is shown only to the caller and the deciders, and is deleted (becomes `null`)
  when the approval is consumed, denied or expires. A platform bounds its size; a call whose
  canonical arguments exceed the bound is not held but answered with `arguments_too_large`
  (§9.9.6). 16 KiB is a reasonable bound.
- **Deciding.** `POST /tool-approvals/{id}/decide` with
  `{"decision": "approve" | "deny", "note": "…", "revision": 1}`, as for access requests (§8.18).
  Deciders are administrators and owners of the connector, but **never** the caller who is held,
  even an administrator (`403 scope_required`).
- **States.** `pending`, then `approved`, then `consumed` once the identical call has run; or
  `denied`; or `expired`. An approval expires a platform-defined time after it was created (fifteen
  minutes is typical); an approved approval that has not been used expires at the same instant.
- Approval ids are opaque strings chosen by the platform.

### 8.21 DELETE …/stages/{s}: remove a registration (RECOMMENDED)

`DELETE {cp}/projects/{p}/apps/{a}/stages/{s}`. Owner or admin (§8.1). Body empty.

**Why.** Credentials can be revoked and a registration suspended, but without a removal every test
run and every retired application leaves a registration behind, and a platform that keeps upstream
objects per registration (§17, *Upstream objects*) has no event on which to release them.

- The platform revokes every credential of the registration, within the bound of §8.10, and removes
  its workload bindings and secret-store target. It then releases the upstream credentials and other
  upstream objects it created for the registration, or records them for later release.
- Usage already recorded is kept (§14), still attributed to `(project, app, stage)`.
- `204 No Content`; `404 unknown_stage` when the stage is not listed in discovery (§11);
  `404 not_found` when the registration does not exist or is not visible to the caller. A repeated
  `DELETE` is `404 not_found`.
- A later `PUT` of the same stage creates a new registration, which goes through approval like any
  first request. Limits are counted per `(project, app, stage)` (§9.7), so the new registration
  starts with the consumption already recorded in the current limit period: deleting and recreating
  a registration does not reset its monthly limit.
- The app record (§8.6) is not removed.

A platform SHOULD offer it [D8.21-1] and then advertises `controlPlane.registrationDelete: true`
(§6.3). A platform that does not offer it answers `405` with an `Allow` header listing the methods it
does serve on the path. It is not in the `platform` level's MUST list (§16.1).

### 8.22 Agent setup (OPTIONAL)

*Added after Draft 3.*

**Why.** The Agent Setup Protocol [ASP] lets a client configure a person's coding agent from a host
name: the person signs in, picks a *profile*, and the client writes the agent's configuration. It
says nothing about projects, grants or keys. This protocol does, and leaves configuring a tool to
the client (§15). A platform that serves both lets any [ASP] client set up a tool for one of its
projects, without that client knowing this protocol.

**Neither requires the other.** A platform conforms to this protocol without serving [ASP], and an
[ASP] platform needs none of this document. Agent setup is another way to reach §8.6–§8.8. It grants
nothing that the same person could not obtain there with a `develop` token.

**Documents.** A platform that offers agent setup advertises `agentSetup` (§6.3) and serves three
things as [ASP] defines them, at the platform URL, outside `{cp}`, and with the `snake_case`
members of [ASP]:

1. The service document, at `{platform}/.well-known/agent-setup`. `publishes_provider` MUST be
   `true`, `tools` MUST name the tools the platform publishes for, and `loopback_redirect_uris` MUST
   hold at least one URI: a client may not guess one, so without it nobody can sign in.
2. The protected-resource metadata it names. `resource` MUST equal `platform.id`,
   `authorization_servers` MUST be exactly `[auth.issuer]`, and `client_id` MUST equal
   `auth.clientId`. `scopes_supported` MUST contain `auth.scopes.develop`, MAY contain
   `offline_access`, and MUST NOT contain the deploy or admin scope.
3. The profiles document and one credential URL per profile. Both accept exactly the tokens L2
   accepts from a person (§5.6).

`auth.clientId` MUST be registered at the issuer for the code grant with PKCE and for each published
loopback redirect URI, as the exact string published. A platform that cannot arrange that does not
advertise agent setup. The issuer SHOULD send `iss` in the authorization response [RFC9207], and say
so in its metadata: a hostile host can forward the browser to the issuer's own sign-in page, with
this platform as `resource`, and only `iss` tells the client that the code is not for that host.

The operator SHOULD also configure the issuer so that `auth.clientId` cannot obtain the deploy or
admin scope, through the code grant or the device grant, or keep administration on a separate
client. The rule in item 2 binds only an honest platform; a hostile document can ask for any scope,
and only the issuer can then refuse it. An operator whose people deploy from their own machine with
this client (§7.1) cannot refuse it the deploy scope in the device grant, and is left with the page
described next and the deployer binding (§7.5).

**The device grant is not protected by `iss` or `resource`.** `auth.clientId` is public and serves
both grants, so a hostile host can start a device sign-in of its own at the genuine issuer and send
the person's browser to the genuine verification page (§17). On a platform that advertises agent
setup, that page, whether the issuer's or the broker's (§7.2), MUST therefore name the client and
the scopes requested, and MUST tell the person to stop if they did not start a device sign-in
themselves.

```json
{
  "v": 1,
  "platform": { "name": "Tangkraft AI", "documentation": "https://home.tangkraft.test/ai" },
  "tools": ["codex"],
  "profiles": "https://ai.tangkraft.test/agent-setup/v1/profiles",
  "authorization": "https://ai.tangkraft.test/.well-known/oauth-protected-resource",
  "loopback_redirect_uris": ["http://localhost:51789"],
  "publishes_provider": true
}
```

```json
{
  "resource": "https://ai.tangkraft.test",
  "authorization_servers": ["https://login.tangkraft.test/7c1e0000-0000-4000-8000-000000000001/v2.0"],
  "client_id": "7c1e0000-0000-4000-8000-0000000000c1",
  "scopes_supported": ["api://ai.tangkraft.test/ai/ai.develop", "offline_access"]
}
```

A client that signs in through these documents follows [ASP] for the `resource` parameter, and the
platform relies on its audience check (§5.6). On a brokered platform the device grant is published
only in this protocol's discovery document, so a client that knows only [ASP] and cannot open a
browser has no way to sign in there.

**Profiles.** The platform publishes one profile for each project in the caller's `/me` (§8.2), at
one stage the operator chooses among those with `developerKeys: true`, normally `dev`. The profile's
`id` is the project's id. It MUST NOT change later, because clients and repositories store it. An
operator that publishes a further stage gives those profiles the id `{project}.{stage}`, which cannot
collide: a project id has no `.` (§5.4). A platform MUST NOT publish a stage profile whose id would
be longer than 64 characters: [ASP] allows no more, and a client then rejects that profile.
Reading the document MUST NOT create or change a registration.

| [ASP] member | Value |
| --- | --- |
| `source.id` | A short name the operator chooses and keeps |
| `source.display_name`, `source.origin` | `platform.name`, `platform.id` |
| `subject.handle` | `username` from `/me` |
| profile `id`, `display_name` | The project's `id` and `displayName` |
| `provider.base_url`, `provider.wire_api` | `inference.openai.baseUrl`, `responses` |
| `provider.auth.env_var` | A label the operator chooses, the same in every entry of the profile |
| `provider.auth.header` | Absent if `authorization` is an accepted key header, otherwise one that is. Accepted means in `inference.openai.keyHeaders` if present, else in `credentials.keyHeaders` |
| `model.allow` | The model roles (§10) the person can use here, as described below |
| `model.default` | REQUIRED. `code` if it is in the list, otherwise `chat`, otherwise the operator's choice from the list |
| `mcp_servers[]` | If `inference.mcp.credentials` contains `key`: `inference.mcp.serverName` and `.url`, with `auth.env_var` as above and `auth.header` by the same rule, judged by `credentials.keyHeaders` alone |
| `credential` | A URL at the platform URL |
| profile `expires_at` | SHOULD be present and minutes ahead, not hours. A client that still has a good key reads the profiles again only when this has passed, so without it a withdrawn project stays on the person's machine, with a key that no longer works, until they connect again or the key is due |
| `default` | Present only when there is exactly one profile: a client does not guess a project (§8.6) |

**Hosted tools.** Some coding agents ask the model endpoint to run a web search on every request. A
platform that does not allow it answers `400 field_not_allowed` (§9.10), which refuses the whole
request. [ASP] therefore has the client turn such tools off where it applies a `provider`; the
platform publishes nothing for it. A client that writes the same configuration without [ASP] SHOULD
do the same. A platform that does allow them MAY tell the person how to turn them on.

**Which roles.** Only roles whose platform model speaks `openai.responses`. If the setup application
(below) has a registration at the stage, the list holds the roles in its grant. If it has none, the
list holds the roles that would be granted to this project at this stage under §8.7 and §10.2; the
operator MAY narrow it. A role that would be denied is never listed, because one denied role can deny
the whole registration.

A profile whose list would be empty is not published. A platform MUST NOT publish a profile without
`provider` to say that a model is unavailable, pending or suspended: [ASP] defines an absent
`provider` as "use your own model account", and the project's work would leave the platform unseen.

**The credential.** `POST` to the credential URL does what a developer client does in §8.6–§8.8, on
the person's behalf:

- **The setup application.** It uses one application id per project that the operator sets aside for
  this, `agent-setup` in the example. If that application has no registration at the stage, the
  platform makes one, as the calling person, for the listed roles and under the grant rules of §8.7.
  It MUST NOT change a registration that exists, create a project, or approve anything, and it MUST
  NOT keep a registration it made here whose grant is denied. An owner who wants another role
  later changes the registration as any other (§8.7).
- **Refusals come first.** It mints nothing for a registration that is pending, suspended or denied.
- **The key.** It mints a developer key (§8.8.1) and answers its value as `value` and its expiry as
  `expires_at`. Every rule for developer keys holds: holder, lifetime, hash, caps, kill switch. It
  MUST NOT revoke or replace the person's other keys: another session may be using one.
- **Only a usable key.** It answers `200` when the key works, because the [ASP] answer has no
  `readyAt`. It MUST wait at least until the `readyAt` it would have sent; giving up earlier would
  make every retry start over with a new key. If it then gives up, or the client has closed the
  connection, it MUST revoke the key, since nobody will ever hold it.

It refuses with a problem document (§5.5) whose `detail` a person can act on, because `detail` is all
an [ASP] client shows:

| Answer | When |
| --- | --- |
| `403 registration_pending` | With `approvalUrl`, and the link also in `detail` |
| `403 registration_suspended` | |
| `403 model_not_allowed` | The grant is denied, or no role can be granted |
| `404 not_found` | The project is not in the caller's `/me`. An [ASP] client then reads the profiles again and drops this one. `not_a_member` is not used here: it would confirm that the project exists (§8.4) |
| `429 too_many_credentials` | No `Retry-After`. `detail` MUST say when the person's next key expires or where to revoke one, because [ASP] has no call for it |
| `502 upstream_unavailable` | As §8.8.1 |
| `503 upstream_capacity_exhausted`, `503 credential_not_ready` | With `Retry-After`. `credential_not_ready` is also the answer when the key was revoked, or its registration removed, while the key was being made, since a new request can succeed. If the person has lost the project or the registration is suspended, the row above that says so applies |

**The `ai_platform` member.** A platform SHOULD add this object to each profile, so that a client
that knows both protocols can tell which registration the profile stands for:

| Member | Type | Meaning |
| --- | --- | --- |
| `platform` | URI | `platform.id` |
| `project`, `app`, `stage` | string | The registration the credential belongs to. It may not exist until the first credential call; a `404` on L2 then means "not yet registered" |

**A client that knows both protocols** fetches this protocol's discovery document from the origin of
`profiles`, under the rules of §6.4, before it signs in. If the platform answers that there is
none (`404`, or something that is not this protocol's document), it treats the platform as a plain
[ASP] platform and ignores `ai_platform`. If the answer names an `ai-platform/` version but is not
valid, or the platform cannot answer (`429`, `5xx`, no connection), the client MUST NOT sign in:
otherwise a broken document would switch these checks off. If there is a valid one, the client:

- MUST refuse the platform when the metadata's issuer, client id or resource differ from discovery,
  or when `scopes_supported` lists the deploy or admin scope;
- MUST request only `auth.scopes.develop` and, if it wants a refresh token, `offline_access`;
- MUST refuse a profile whose `provider.base_url` or `mcp_servers[].url` is not
  `inference.openai.baseUrl` or `inference.mcp.url`;
- MUST ignore an `ai_platform` whose `platform` is not that origin.

A profile for the project `kundeservice`, read at 09:00 UTC:

```json
{
  "id": "kundeservice",
  "display_name": "Kundeservice",
  "provider": {
    "base_url": "https://ai.tangkraft.test/openai/v1",
    "wire_api": "responses",
    "auth": { "env_var": "TANGKRAFT_AI_KEY" }
  },
  "model": { "default": "chat", "allow": ["chat", "chat-small"] },
  "mcp_servers": [
    {
      "name": "platform",
      "url": "https://ai.tangkraft.test/mcp",
      "auth": { "env_var": "TANGKRAFT_AI_KEY" }
    }
  ],
  "credential": "https://ai.tangkraft.test/agent-setup/v1/kundeservice/credential",
  "expires_at": "2026-12-21T09:05:00Z",
  "ai_platform": {
    "platform": "https://ai.tangkraft.test",
    "project": "kundeservice",
    "app": "agent-setup",
    "stage": "dev"
  }
}
```

Where a platform does not advertise `agentSetup`, a client that knows both protocols can still build
the same configuration itself from `/me`, the catalogue and §8.6–§8.8.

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
| MCP | `{platform}/mcp` | OPTIONAL, advertised by `inference.mcp`: `POST` (§9.9) |

Request and response bodies, streaming (server-sent events) and headers are those of the OpenAI API
[OpenAI.API] and the Anthropic Messages API [Anthropic.Messages] respectively. The platform MUST pass
the `anthropic-version` request header unchanged to every platform component and upstream that
speaks the Messages API [D9.1-3], and MUST NOT redirect any of these paths [D9.1-1]. The classic
Azure OpenAI routes (`/openai/deployments/{d}/…`) are not part of the protocol.

`anthropic-beta` is a platform-owned header (§9.10, §19.17): beta flags switch on features of every
class §9.10 names, such as a longer cache lifetime, server-side tools that call addresses the caller
names, files stored at the upstream, and other price classes. Each comma-separated value is either on
the platform's allow-list, or the request MUST be refused with `400 field_not_allowed` naming the
value. A request whose values are all allowed MUST reach every platform component and upstream that
speaks the Messages API with the header unchanged [D9.1-3]; a platform never edits the list.

A platform MUST NOT relay a request on a path below `{platform}/openai` or `{platform}/anthropic`
that this section does not list. It answers `404` in the surface's native error shape [D9.1-6]. The
one exception (added after Draft 3) is a path that the definition of a protocol in
`models.protocols` adds (§9.12).
Unlisted paths of the upstream APIs (stored responses, files, batches, vector stores) read and write
state that every registration sharing the upstream credential would share.

For a model whose catalogue entry lists `anthropic.messages` in `translated` (§8.3, §10.3),
`count_tokens` MAY answer an estimate [D9.1-2]; the platform SHOULD then send the response header
`{prefix}token-count: estimate` [D9.1-5].

*Informative.* Request bodies are relayed as the caller wrote them, apart from §9.4 and §9.10, so a
client cannot assume that every model accepts the same parameters. Measured examples: newer
reasoning models refuse `max_tokens` on Chat Completions and require `max_completion_tokens`, and
spend part of an output budget on reasoning, so a small budget can yield an empty answer; on Messages
the first content block of an answer can be a thinking block. Clients and conformance suites choose
these parameters per model.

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
use `Authorization` and ignore the others [D9.2-2]. *Informative:* an API-management product used as
the origin (§4.7 (c)) typically reads its own key header before `Authorization` and needs explicit
configuration to meet this rule.

The platform MUST NOT send any credential header the caller presented to an upstream [D9.2-4], and
MUST send exactly one credential to an upstream: its own upstream credential, in the one header that
upstream expects [D9.2-6]. Upstreams differ in how they treat two credentials (one refuses the
request, another silently prefers one of them), so a second header is never harmless. A platform key
reaches no upstream (§5.2).

**Person tokens on `/mcp`.** People reach governed tools through agents that hold either a
developer key or the person's own develop-scoped token, so `/mcp`, and only `/mcp`, also accepts a
**person token**. On `/mcp`, a value of three base64url segments is a person token when its issuer
is `auth.issuer` (or `auth.tokenExchange.issuer`), its audience is `auth.audience`, and it carries a
delegated scope: a space-separated value of its `scp` or `scope` claim equals the string advertised
in `auth.scopes.develop` or `auth.scopes.admin`, or equals that string's final segment after its
last `/`. The second form exists because identity providers that prefix scopes with the audience
in requests often issue the bare name in tokens. For example, with `auth.scopes.develop` advertised
as `api://ai.tangkraft.test/ai/ai.develop`, a token with `scp: "ai.develop"` is a person token;
with `ai.develop` advertised, a token with `scope: "ai.develop openid"` is one. Any other
three-segment value on `/mcp` is refused with `401 invalid_credential` in this version, including
a workload token (Appendix A, issue 25). On `/openai` and `/anthropic` nothing changes.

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

1. a model role in the grant resolves to its platform model [D9.4-1];
2. a granted platform model (including a granted pin) passes through [D9.4-2];
3. anything else is `403 model_not_allowed` [D9.4-3].

A request body whose top-level object has more than one `model` member MUST be refused with
`400 invalid_request` [D9.4-6], on every data plane the platform runs. JSON parsers differ in which
duplicate they keep, so a platform that judged one value and forwarded the original bytes could let
the upstream act on a model that was never granted; the same holds for every platform-owned member
(§9.10 rule 2).

**Only the granted model is served.** The upstream model is then chosen by the platform. The platform
MUST ensure that the upstream serves only the platform model the request resolved to [D9.4-7]:

- A request body member other than `model` that selects a model, a provider, a route or a fallback
  (a list of alternative models, provider ordering, a gateway's routing options) is a platform-owned
  member of class routing (§9.10). It MUST be refused with `400 field_not_allowed` naming the
  member, unless its value is one the platform's policy allows (§9.10 rule 1) and it can only select
  the upstream model the request resolved to (for example a provider order the platform itself
  configured for that model).
- A request header that does so MUST NOT reach the upstream; the platform MAY refuse the request
  instead. Request headers forwarded to an upstream SHOULD follow an allow-list (the headers of
  §9.1 and those the surface needs, such as `content-type` and `accept`) rather than a deny-list,
  because routing upstreams keep adding control headers and some of them let a header win over the
  body's `model`.
- The platform SHOULD verify, where the upstream's answer reports it, that the model served is the
  one it asked for, and answer `502 model_unavailable` on a mismatch [D9.4-10]. "The one it asked
  for" is judged modulo the upstream's own aliases: an upstream that answers a model name with a
  dated snapshot of that model has served it. The check matters where an upstream can route a request
  to another provider or model (a routing gateway reports the provider and model that served it); a
  platform MAY limit it to such upstreams. On a streamed answer it SHOULD check the first event
  before relaying anything. A platform that detects a mismatch after relaying has begun, on a surface
  whose streaming shape has an error event, MUST end the stream with that error event carrying
  `model_unavailable` rather than let the stream complete normally [D9.4-10].

**The response's `model`.** The response's `model` field SHOULD contain the value the caller sent, so
SDKs that compare it do not fail [D9.4-4, D9.4-5]. A platform that relays the answer without parsing
it MAY leave the upstream's value in place; it SHOULD then send the response header `{prefix}model`
with the platform model the request resolved to [D9.4-9]. Clients MUST NOT treat a different `model`
value as an error. Upstreams often answer with a dated snapshot name, so naming platform models after
upstream models does not make the two equal.

### 9.5 Caller context

For each request on `/openai` and `/anthropic`, the platform MUST send a set of caller-context headers named
`{prefix}{key}` to replay platforms (§13) and to every platform component it forwards through
[D9.5-1, D9.5-2, D9.5-3]. Toward any other upstream, including a model service run by a third party
that processes data for the operator under a data-processing agreement, the platform MAY send them
only where the operator has explicitly configured that upstream to receive them; without that
configuration it MUST NOT send `developer` [D9.5-4] and SHOULD NOT send the others. An upstream's
status as a data processor is not that configuration. Where `developer` leaves the platform
components, it SHOULD be a pseudonymous identifier rather than an e-mail address (§18). What reaches
a tool upstream on `/mcp` is governed by §9.9.
The headers are:

- every key/value of the registration's `context` (§8.7);
- the reserved keys `project`, `app`, `stage`, and `developer` (developer keys only).

Two further reserved keys are sent only by `/mcp` (§9.9.5): `user`, the username of the person
behind the call for any kind of credential, and `connector`, the connector id. They are reserved on
every surface. On `/mcp` the
registration's `context` keys are sent for callers with a key exactly as on the other surfaces;
callers with a person token have no registration and send none.

The platform sets reserved keys and **overrides** any value the application supplied for them. A
caller's header for a reserved key that the platform does not set on this request (`user` and
`connector` on `/openai` and `/anthropic`, `developer` for a deployment key) MUST be removed, not
relayed [D9.5-3]: an upstream that trusts `{prefix}user` on `/mcp` must not receive a forged one
from another surface.
Applications MAY send further `{prefix}{key}` headers for non-reserved keys; the platform MAY pass
them through. When the registration's `context` sets no `projectName`, it defaults to the project's
display name.

Context keys MUST match `^[A-Za-z][A-Za-z0-9]*$`. The header name is the prefix followed by the key
verbatim; header names are case-insensitive, so receivers MUST compare keys case-insensitively.

Tangkraft's platform advertises the prefix `ai-platform-`. Other platforms MAY advertise another
prefix; clients and replay platforms MUST read it from discovery.

Caller context is not attribution. An upstream's own attribution member (§9.10) is a separate
channel, set by the platform, and never carries the caller-context values.

### 9.6 Response headers

Every successful L3 response MUST carry:

| Header | Value |
| --- | --- |
| `{dataBoundary.servedGeographyHeader}` | Where this request was processed (§12.1), e.g. `SE`, `EU`, `local` |
| `{prefix}project`, `{prefix}app`, `{prefix}stage` | The registration that was charged |

These are for log correlation [D9.6-1 to D9.6-5]. The geography header is the platform's own claim,
not independent evidence. Its value is one geography token, or several separated by commas, and MUST
be the location the platform enforced for this request: the pinned region or the deployment's
location, within the model's catalogue `geography`, or `unknown` when nothing was pinned (§12.3)
[D9.6-6]. It MUST NOT be `global` (§12.1).

**Relayed response headers.** Of an upstream's response headers the platform SHOULD relay only those
on an allow-list [D9.8-8]: `content-type`, the headers streaming needs, `cache-control`,
`retry-after`, and the de-facto rate-limit headers under the conditions of §9.7. The platform's own
headers (`{prefix}*`, the geography header) are added by the platform. A deny-list of known upstream
headers is not enough: upstreams add new ones that name their servers, routes, accounts and request
ids (§9.11).

On `/mcp` the geography header is REQUIRED on every HTTP `200` answer. The `project`, `app` and
`stage` headers are sent only when the caller presented a key, and name that key's registration;
calls with a person token carry none, because no registration is charged.

### 9.7 Limits

Limits are enforced per registration, by a platform component (§8.7 grant rule 6), and counted per
`(project, app, stage)`: every key of the registration draws on one count, and a registration
removed and created again in the same period (§8.21) continues it. The platform MAY leave the
counting to a platform component other than its own gateway, such as a proxy the operator runs or
the API-management product of topology (c) (§4.7). An upstream credential is not a platform
component, even when it is held for this registration alone and configured with the grant's
limits: its limit is a *mirror*, a backstop that runs on the upstream's lagging billing, and the
platform still counts. A platform that forwards over an upstream credential shared by several
registrations counts in any case. A grant MAY carry the reason `limits.platform-only` to say that no
upstream credential mirrors a limit.

**Overshoot.** A limit MAY be enforced on the request after the one that crossed it, but the
overshoot MUST be bounded [D9.7-7]. The platform either reserves against the window, before it
forwards a request, the most the request can consume (its input plus its output budget:
`max_tokens`, `max_output_tokens` or `max_completion_tokens`, or a cap of the platform's own when
none is sent) and settles the reservation from the answer, or it limits the number of concurrent
requests per registration, so that the overshoot is at most that many output budgets. Without
either, a caller sending many requests in parallel just under the limit can exceed it by any amount.
A platform that learns token counts only after a delay (from an upstream's usage report, §14.2)
cannot bound the overshoot of a token limit, and MUST leave such a limit out of the grant with
`limits.unsupported` unless another platform component counts it. On a shared or pooled upstream
credential, the platform's counting is what keeps one registration from consuming more than its
grant of the operator's account.

**A registration's limit.** When a limit of the registration is reached, the caller MUST receive
status `429` with `Retry-After` (seconds) in the surface's native error shape, with the code
`token_limit_exceeded`, whichever component detected it [D9.7-1, D9.7-2, D9.7-4]. It is the code for
every limit of the registration, including `requestsPerMinute`. The platform SHOULD also send
`{prefix}limit` naming the limit that was hit [D9.7-3]: `tokensPerMinute`, `tokensPerMonth` or
`requestsPerMinute`, or a limit a protocol definition names (§9.12). Every limit name §8.7 accepts in `requestedLimits` has a `{prefix}limit` value.
For a monthly quota, `Retry-After` is the number of seconds until the period resets. A refusal by a
mirror (an upstream credential held for this registration alone and configured with one of its
limits, such as a per-credential spend cap) means that limit is reached by the upstream's count: it
MUST be answered as `token_limit_exceeded` with the matching `{prefix}limit`, whatever status the
upstream used. A platform that derives a mirror's currency cap from a token limit rounds the cap
up, so that the mirror is never stricter than the grant, and records the price it used.

**The operator's budget.** When an upstream refuses because the operator's account has no credit,
its budget or spend cap is spent or its quota is used up, and the refusal is not a mirror's, no
registration has reached a limit of its own. The platform MUST answer `503 upstream_budget_exhausted`
with `Retry-After` and without `{prefix}limit` [D9.7-6]. It classifies such a refusal by its
meaning, not by its status: upstreams signal it with `402`, with a `429` whose code or message names
a quota or spend limit, with a `422`, or with a `403` (§9.11). *Informative:* one provider documents
exhausted credit as `429` with the code `insufficient_quota`; no budget refusal of any upstream has
been captured live while this draft was written (Appendix A, issue 41).

**The upstream's limit.** A `429` from an upstream that the platform has not identified as a mirror's
refusal or as an exhausted budget means the upstream is throttling the platform, not the
registration. The platform MUST answer it with status `429`, the upstream's `Retry-After` when there
is one, and the code `upstream_rate_limited` [D9.7-5], never `token_limit_exceeded`. A client retries
after `Retry-After` and does not report an exhausted quota.

**Rate-limit headers.** The platform MAY additionally send the de-facto rate-limit headers that
OpenAI and Anthropic SDKs read, with values for the registration's own limits; it MUST NOT rely on
clients reading them. It SHOULD NOT relay an upstream's rate-limit headers when they describe a scope
wider than the registration, such as the operator's whole account [D9.8-8]: they would tell one
application how much capacity every other application of the operator has left.

### 9.8 Data-plane errors

Errors on the data plane use each surface's **native error shape**, so every SDK raises its own
typed exception. Clients MUST rely on the HTTP status and the protocol `code`, not on `type`.

On `/openai`:

```json
{ "error": { "message": "Model 'example-large-1' is not granted to kundeservice/support-assistant (prod).",
             "type": "invalid_request_error", "param": "model", "code": "model_not_allowed" } }
```

On `/anthropic`:

```json
{ "type": "error",
  "error": { "type": "permission_error",
             "message": "model_not_allowed: model 'example-large-1' is not granted to udvikling/coding-agent (dev)." } }
```

| Code | Status | OpenAI `type` (RECOMMENDED) | Anthropic `error.type` (RECOMMENDED) | Meaning |
| --- | --- | --- | --- | --- |
| `invalid_credential` | 401 | `invalid_request_error` | `authentication_error` | Unknown, expired or revoked key; invalid workload token; no binding. Also, where §8.8.1 allows it, a key minted with a `readyAt` that has not yet passed |
| `model_not_allowed` | 403 | `invalid_request_error` | `permission_error` | `model` is neither a granted role nor a granted platform model |
| `boundary_violation` | 403 | `invalid_request_error` | `permission_error` | The only available source is outside the registration's boundary |
| `registration_pending` | 403 | `invalid_request_error` | `permission_error` | Not yet approved |
| `registration_suspended` | 403 | `invalid_request_error` | `permission_error` | Kill switch |
| `stage_mismatch` | 403 | `invalid_request_error` | `permission_error` | Credential used against a stage it was not issued for |
| `token_limit_exceeded` | 429 | `rate_limit_error` | `rate_limit_error` | A limit of the registration was reached (§9.7) |
| `invalid_request` | 400 | `invalid_request_error` | `invalid_request_error` | The body is not a JSON object the platform can read, or names `model` or another platform-owned member more than once (§9.4, §9.10) |
| `field_not_allowed` | 400 | `invalid_request_error` (`param`: the member) | `invalid_request_error` | A platform-owned member or a model-selecting member with a value the platform does not allow, or an `anthropic-beta` value not on the platform's allow-list (§9.1, §9.4, §9.10) |
| `upstream_rate_limited` | 429 | `rate_limit_error` | `rate_limit_error` | The upstream is throttling the platform, not this registration (§9.7) |
| `upstream_unavailable` | 502 | `server_error` | `api_error` | The upstream is unreachable, failing, or refuses the platform's own credential (§9.11) |
| `model_unavailable` | 502 | `server_error` | `api_error` | The model is granted, but the upstream does not serve it now, or served another (§9.4, §9.11) |
| `upstream_budget_exhausted` | 503 | `server_error` | `overloaded_error` | The operator's upstream account has no credit or budget left (§9.7) |
| `credential_not_ready` | 503 | `server_error` | `overloaded_error` | The key was minted but is not usable yet (§8.8.1) |

The Anthropic error shape has no `code` member, so the platform MUST begin `error.message` with the
code followed by a colon [D9.8-2]. On `/openai` the protocol code is `error.code` [D9.8-1]. An
answer for any case in the table above carries that case's code; `null` is not a code [D9.8-1]. The `503` answers
carry `Retry-After` [D9.7-6, D9.8-14].

Each `403` code has a row of its own: `model_not_allowed` [D9.8-3], `registration_suspended`
[D9.8-4], `boundary_violation` [D9.8-6], `registration_pending` [D9.8-9] and `stage_mismatch`
[D9.8-10]; a revoked key is `401 invalid_credential` [D9.8-5].

On `/mcp` the native shape has two layers. Refusals **before** the body is accepted as JSON-RPC
(`400`, `401`, `403`, `405`, `413`, `415`) are `application/problem+json` (§5.5): `401` and `403`
with the codes above, and `400`, `405`, `413` and `415` with `invalid_request` (§9.9.1). Everything
after that is JSON-RPC 2.0: JSON-RPC errors and tool results as defined in §9.9.6, with the
protocol code in `data.code` or `_meta`. A platform that cannot reach its own tool-catalog
component still answers a parsed JSON-RPC request in JSON-RPC, never with an HTTP `502`.

Upstream errors (4xx from the upstream for a malformed body, 5xx, overload) SHOULD be passed through
in the same native shape [D9.8-7], with upstream identifiers removed (§9.11), except the upstream
answers §9.11 lists, which the platform answers with codes of its own.

### 9.9 The MCP surface: `{platform}/mcp` (OPTIONAL)

**Why one endpoint.** An agent that uses tools from five servers needs five configurations, five
credentials and five places where access is decided, and the organisation cannot see the calls as
a whole. The platform's MCP surface is a single Model Context Protocol server [MCP] at a fixed path
of the platform URL. It lists exactly the tools the caller's groups were granted, forwards calls to
the upstream that owns them, holds the calls that need approval, and records every call. An MCP host
configures it once, with the credential its person or workload already has.

This section applies when discovery has `inference.mcp` (§6.3). A platform without it answers
`POST /mcp` with `404`. A platform that serves `/mcp` MUST NOT list a tool it cannot route: every
tool in `tools/list` either runs (policy `direct`) or can be held for approval and then run (policy
`ask`).

#### 9.9.1 Transport and credentials

- `/mcp` speaks MCP over the streamable HTTP transport with JSON-RPC 2.0 [JSON-RPC], **stateless**:
  the platform issues no session id and answers `POST` only; `GET` and `DELETE` are `405`. A
  request MAY carry `MCP-Protocol-Version` with `2025-03-26`, `2025-06-18` or `2025-11-25`; without
  the header the platform treats the request as `2025-03-26`. A request whose header carries any
  other value is refused with `400 invalid_request`, as MCP requires for an unsupported protocol
  version, and the problem's `detail` SHOULD list the accepted values. Answers are
  `application/json`, also to a client that accepts `text/event-stream`.
- **Batches.** Under `2025-03-26` a JSON array body is a batch: each element is handled as its own
  request, the answers form one JSON array, notifications get no element, and a batch of only
  notifications gets `202`. Under later revisions a batch is JSON-RPC error `-32600`. Each
  `tools/call` in a batch is recorded and held on its own.
- **Credentials** (`inference.mcp.credentials`):
  - `key`: an L3 key in any header of `credentials.keyHeaders`, with the precedence of §9.2. The
    registration MUST be approved and not suspended (`403 registration_pending`,
    `403 registration_suspended`). Developer keys and deployment keys both work.
  - `bearer`: `Authorization: Bearer <person token>`, validated exactly as on L2 (§5.6) and holding
    the develop scope (§9.2, *Person tokens on `/mcp`*).
  - A workload token is refused with `401 invalid_credential` in this version (Appendix A,
    issue 25).
- **Refusals before JSON-RPC** use `application/problem+json` (§5.5): `401` and `403` with the
  credential and registration codes above (`invalid_credential`, `registration_pending`,
  `registration_suspended`), and `invalid_request` for the rest: `400` for an unsupported
  `MCP-Protocol-Version`, `405` for `GET` and `DELETE`, `413` for a body larger than the platform
  accepts, `415` for a body whose media type is not `application/json`. Once the body is accepted,
  every answer is JSON-RPC (§9.9.6).
- **Challenges.** `WWW-Authenticate: Bearer resource_metadata="…"` is sent only when the feature
  `mcpOAuth` is offered **and** the request carried no credential at all. A presented but invalid
  credential never gets a challenge, so a host configured with a key is never pushed into an OAuth
  sign-in it cannot complete.
- **`mcpOAuth`** (OPTIONAL). A platform offering it serves anonymous OAuth protected-resource
  metadata [RFC9728] at `inference.mcp.resourceMetadata`, conventionally
  `{platform}/.well-known/oauth-protected-resource/mcp`:
  `{"resource": "{platform}/mcp", "authorization_servers": ["{auth.issuer}"],
  "scopes_supported": ["{auth.scopes.develop}"], "bearer_methods_supported": ["header"]}`. A token
  obtained that way is accepted when its audience is `auth.audience`; the `resource` the host sent
  need not appear in the token.

#### 9.9.2 Principals

`/mcp` resolves each credential to a **principal**: a person, a workload, or both.

| Credential | Person | Workload |
| --- | --- | --- |
| Person token | the token's person, with its claims | none |
| Developer key | the key's developer, with the claims last observed for that person | the key's registration `(project, app, stage)`, holder `developer` |
| Deployment key, exchanged key | none | the key's registration, holder `deployment` |

- **Last observed claims.** A key carries no token, so the platform keeps, per username, the claims
  named in `toolCatalog.claims` from the most recent person token it validated for that person (on
  L2, on `/mcp`, or while minting), with the time it observed them, and evaluates claim rules for a
  developer key against them. A person with no observation has no claims; explicit `people` rules
  still match. These observations SHOULD survive a restart of the platform.
- **Effective groups** are the groups the person is a member of together with the groups the
  workload is a member of (Appendix A, issue 23).
- **Effective tools** are the tools of every catalog grant, declared or requested (§8.17, §8.18), of
  every effective group, restricted to `active` tools of connectors that are `ready` and enabled.
- A grant, a revoked request or a disabled connector takes effect within 5 seconds.

#### 9.9.3 Exposed tool names

A tool is exposed as `{connectorId}_{upstreamToolName}`, for example
`field-service_list_service_orders`. Connector ids contain no `_` (§5.4), so the first `_` splits the
name unambiguously. An exposed name MUST match `^[A-Za-z0-9_-]{1,64}$`; a tool whose name would not
cannot be activated (§8.16.1). Hosts that prefix tool names with the server name will show, for
example, `platform` followed by the exposed name.

#### 9.9.4 Methods

| Method | Behaviour |
| --- | --- |
| `initialize` | `protocolVersion`: the client's if accepted, otherwise `2025-06-18`; `capabilities: {"tools": {"listChanged": false}}`; `serverInfo.name` equal to `inference.mcp.serverName`; `instructions` MAY tell the model that access is granted to groups |
| `notifications/*` | `202 Accepted`, empty body |
| `ping` | `{}` |
| `tools/list` | Every effective tool of the caller (§9.9.2), sorted by exposed name, without pagination. Each tool carries its exposed `name` and the upstream's `title`, `description`, `inputSchema`, `outputSchema` and `annotations` unchanged, plus `_meta` with `ai-platform/connector` (the connector id) and `ai-platform/policy` (`direct` or `ask`), §19.16. An empty list is a valid answer |
| `tools/call` | §9.9.5 |
| any other method | JSON-RPC error `-32601`. This version aggregates tools only (Appendix A, issue 24) |

#### 9.9.5 `tools/call`

The platform processes a call in this order:

1. Resolve `params.name` to a connector and an upstream tool. An unknown name is an error (§9.9.6).
2. A tool that is not among the caller's effective tools is `tool_not_granted` (§9.9.6).
3. Policy `direct`: forward (step 5).
4. Policy `ask`: compute the arguments digest (§8.20). If an approved, unexpired approval exists
   for this caller, tool and digest, mark it `consumed` and forward. Otherwise reuse the pending
   approval for the same caller, tool and digest, or create one, and answer with a **tool result**
   that says so:

   ```json
   { "isError": true,
     "content": [ { "type": "text", "text": "approval_required: create_service_order needs approval. Ask an approver to open https://home.tangkraft.test/tools/approvals/ta_01JF… and then call the tool again with the same arguments." } ],
     "_meta": { "ai-platform/approval": { "code": "approval_required", "approvalId": "ta_01JF…",
                "approvalUrl": "https://home.tangkraft.test/tools/approvals/ta_01JF…",
                "expiresAt": "2026-12-12T10:16:02Z" } } }
   ```

   The result has no `structuredContent`, because the tool's `outputSchema` describes the
   upstream's result, not the platform's. "This caller" means the person when there is one, and the
   workload otherwise. A host that retries a held call MUST resend identical arguments; it MAY carry
   `params._meta["ai-platform/approval"] = {"approvalId": "ta_…"}`. When that id names an approval
   of this caller and tool whose digest differs, the answer is a new `approval_required` whose text
   says that the arguments differ from the held call, so a host that rewrites arguments learns why it
   is asked again. After a denial or an expiry, the next identical call is answered once with
   `approval_denied`; the call after that starts a new approval. An approval is single-use.
5. **Forward** `tools/call` to the upstream with the upstream tool name and the unchanged
   `arguments`, and return the upstream's result verbatim (`content`, `structuredContent`,
   `isError`). The platform MUST strip every credential header and authenticates to the upstream
   with its own credentials. It sends caller context with the advertised prefix (§9.5): for a key
   caller the registration's `context`, then the reserved keys `project`, `app`, `stage` (when
   there is a workload), `developer` (developer keys), `user` (the person's username, for any
   credential) and `connector`. Upstreams MUST NOT authorize on these headers alone (§17).
6. Record the call (§14.3).

#### 9.9.6 Errors

| Case | Answer |
| --- | --- |
| Unknown exposed name | JSON-RPC error `-32602`, `message` beginning `unknown_tool:`, `data: {"code": "unknown_tool"}` |
| Not granted to the caller | JSON-RPC error `-32602`, `message` beginning `tool_not_granted:`, `data: {"code": "tool_not_granted", "requestUrl": "…"}`; `requestUrl` only for a person and with `accessRequests` |
| Held for approval; approval denied or expired | Tool result, `isError: true`, `_meta["ai-platform/approval"].code` `approval_required` or `approval_denied` (§9.9.5) |
| Arguments too large to hold | Tool result, `isError: true`, `_meta["ai-platform/approval"].code` `arguments_too_large` |
| Upstream unreachable, failing or too slow | Tool result, `isError: true`, text beginning `upstream_unavailable:`, `_meta["ai-platform/error"] = {"code": "upstream_unavailable"}`, no `structuredContent` |
| The platform cannot reach its own tool-catalog component | `tools/call`: the `upstream_unavailable` tool result above; any other method: JSON-RPC error `-32603` with `data: {"code": "upstream_unavailable"}` and the request's `id`. Never an HTTP `502` once the body is parsed |
| Malformed JSON-RPC | `-32700` or `-32600`, as JSON-RPC defines |

As on the other data-plane surfaces, clients switch on the protocol `code`, never on the message
text. Errors that concern access (`tool_not_granted`) are JSON-RPC errors so that a host treats
them as a refusal; errors a model can act on (approval, upstream trouble) are tool results so that
the model reads them.

### 9.10 Platform-owned request members

This section and §9.11 apply to `/openai` and `/anthropic` and the model services behind them; tool
upstreams on `/mcp` are governed by §9.9.

**Why.** The OpenAI and Anthropic APIs, and gateways that extend them, accept request members that
change where a request is processed, what the upstream keeps afterwards, what the request costs,
how it is routed, or to whom it is attributed. A caller who can set them can move a registration's
data out of its boundary, make the upstream store prompts the platform promised not to keep, or
spend at a price class the operator never agreed to. These choices belong to the platform's grant,
boundary and contract with the upstream, not to the caller.

A **platform-owned member** (§2.3) is a request body member or header of one of these classes:

| Class | What it changes | Examples (informative) |
| --- | --- | --- |
| location | Where inference runs | an inference-region member |
| retention | What the upstream keeps: stored responses, stored state referenced by id, background results, cache lifetimes | `store`, `background`, `previous_response_id`, `conversation`, `prompt` |
| price | Price class or capacity commitment | `service_tier`, a fast mode |
| routing | Model, provider, route, fallback or deployment (also §9.4) | a fallback model list, a gateway's provider options |
| data access | Makes the upstream fetch data the caller names | a member naming a search index the upstream queries |
| account | Selects the upstream account, organisation, project or workspace | an organisation or project header |
| attribution | Names an end user or profile at the upstream | an end-user id, a user-profile id |

§19.17 lists the members known per surface. The platform MUST treat every member listed there for the
surface it serves, and SHOULD treat any further member it knows its upstream to interpret in one of
these ways, by these rules [D9.4-8]:

1. **The platform decides the value.** For each such member the platform either sets the value
   itself, from the grant, the boundary and its contract with the upstream, or accepts a set of
   values that its policy allows. A value outside that policy MUST be refused with
   `400 field_not_allowed` naming the member (`error.param` on `/openai`, `"<member>: …"` at the start
   of the message after the code on `/anthropic`).
2. **Never silently changed.** The platform MUST NOT drop or rewrite a location, retention, price,
   routing or data-access member that the caller sent, body member or header; it relays it unchanged
   when its value is allowed, and otherwise refuses the request. Account and attribution members
   follow rules 3 and 4. The platform MAY add such a
   member when the caller left it out, because the upstream's default is not what the platform
   enforces (for example `store: false` where the upstream stores by default). A JSON `null` counts
   as absent. A platform-owned member named more than once is refused with `400 invalid_request`.
   The rule binds the operator's configuration as well: a configuration that tells the platform to
   remove such a member, or to relay it without a policy, is a configuration error, not a policy
   (as in rule 5).
3. **Attribution.** Every attribution member the surface defines (§19.17) is platform-owned, whether
   or not the platform uses it: a caller's value MUST be refused or removed [D9.4-8]. Removing is
   allowed here because an attribution value changes nothing about how the request is processed.
   When the platform sets an attribution member itself, the value MUST name the registration, never
   a person [D9.4-8], and SHOULD be an opaque reference rather than the project or app id. Some
   upstreams bill attribution writes; a platform MAY make them optional.
4. **Account and attribution headers** that select or name an upstream account, organisation,
   project, workspace or user profile MUST NOT reach the upstream [D9.4-8]; the upstream account is
   the platform's. The platform removes them or refuses the request.
5. **Consistency with the catalogue.** A value the platform sets or allows MUST agree with what the
   catalogue publishes for the model: a location member with `geography` (§12.3), a retention member
   with `zeroRetention` (§12.5). An operator's configuration that would contradict the catalogue is
   a configuration error, not a policy.
6. `count_tokens` requests are checked like any other, but the platform adds no member to them.
7. **State stored at the upstream.** A member that reads or writes state the upstream stores under
   the upstream credential (a stored response or conversation id, a stored prompt, a file or
   container id, a background result) MUST be refused unless the upstream credential the request is
   sent with serves exactly one registration [D9.10-1]. Otherwise one registration could read what
   another stored. The paths that serve such state directly are not relayed at all (§9.1).

These rules apply in every topology (§4.7). In topology (c) they are part of the configuration the
control plane writes into the API-management product; a platform that cannot express them there does
not conform. Nested members, server-side tools and cache lifetimes are not yet covered by §19.17
(Appendix A, issue 29).

### 9.11 Relaying upstream answers

**Upstream identifiers.** An *upstream identifier* is a value that names something on an upstream's
side: an upstream model or deployment name (except in `model`, §9.4), an account, organisation,
project or workspace id, a key id, a key's hash, a masked key, a deployment URL or API base, the
upstream's request or generation id, the name of the upstream provider or route that served the
request, and billing or cost members. The platform MUST remove upstream identifiers from error
bodies it relays [D9.8-11], and SHOULD remove them from successful bodies and from streamed events
[D9.8-11]. It MAY replace an id with an opaque id of its own in the same shape. Response headers
follow the allow-list of §9.6 [D9.8-8].

One exception is not a leak and cannot be removed: a member covered by an upstream's signature, such
as the signature of a Messages thinking block, is relayed unchanged even though it can reveal which
service produced it, because changing it breaks the next request that sends it back.

**Upstream refusals.** Some upstream answers are about the platform, not the caller. The platform
MUST NOT relay them as they are. The rows are keyed on what the answer means; the status codes are
examples, because upstreams signal the same meaning with different statuses:

| The upstream answers | The platform answers |
| --- | --- |
| `401` or `403` about the platform's own upstream credential | `502 upstream_unavailable`. The body is not relayed, because it can name the key, and the answer is never `invalid_credential` or another code about the caller's credential: a client would discard a good key [D9.8-12] |
| that it does not serve the model (an unknown or retired id, a model the operator's plan does not cover, a refusal of the region asked for) | `502 model_unavailable` [D9.8-13]. An upstream that answers an unknown model and a bad credential alike leaves the platform unable to tell them apart; either way the answer is a `502`, never a `401` |
| that a mirror of one of the registration's limits is reached (a per-registration spend cap, whatever its status) | §9.7: `429 token_limit_exceeded` with `{prefix}limit` |
| that the operator's account has no credit, budget or quota left (`402`; a `429` naming a quota or spend limit; a `422` or `403` from a budget or quota) | §9.7: `503 upstream_budget_exhausted` |
| any other `429` (throttling) | §9.7: `429 upstream_rate_limited` |
| that it refuses the platform's attribution value | `502 upstream_unavailable`; the attribution is the platform's configuration, not the caller's |
| not at all, or a `5xx` | `502 upstream_unavailable`, or the upstream's `5xx` in the native shape with identifiers removed |
| another `4xx` about the request body | relayed in the native shape (§9.8) [D9.8-7] |

### 9.12 Protocol definitions (OPTIONAL)

*Added after Draft 3.*

**Why.** Providers offer more than text: speech, images, documents. Their APIs differ, and their own
SDKs expect them unchanged. This protocol therefore does not define a neutral API for each task. The
platform relays the provider's own protocol, as it does for chat, and this section says what must be
written down before it can do so within a grant.

A **protocol definition** is the published description of one protocol identifier (§19.5). It
belongs to a protocol, not to a provider: two providers that speak the same protocol share one
definition. It states:

1. the identifier, the exact paths and the transport;
2. every place where a request or message can name a model;
3. what a caller may send, and what happens to anything else;
4. what is counted, how, and which limits can be set on it;
5. how a request is refused and how an open session is ended;
6. what state the upstream stores, if any;
7. what a platform component must be able to read to enforce all this.

Which upstream serves the protocol, the credential, and the price agreed with the provider are the
operator's own records. They are not part of a definition and MUST NOT appear in discovery, a grant
or an error.

**Rules for every definition.** They apply to protocols added under this section. The identifiers of
Draft 3 (`openai.chat`, `openai.responses`, `openai.embeddings`, `anthropic.messages`) are defined by
§9.1–§9.11 and get no new requirement here.

- A platform MUST NOT list a protocol identifier unless a platform component enforces the whole
  definition. A component that sees only the opening request of a WebSocket cannot enforce rules
  about the messages after it.
- Every place that can name a model is resolved as in §9.4 and MUST be checked. The platform MAY
  replace or remove a checked name to suit the upstream.
- What a definition does not list, the platform refuses with the code `field_not_allowed`, which has
  status `400` in an HTTP answer and no status inside an open session: paths aside (§9.1), this covers query parameters, message types and members. A request header it does not list
  MUST NOT reach the upstream.
- A JSON message in which any object names a member more than once MUST be refused with
  `invalid_request`, because parsers differ in which one they keep.
- §9.5, §9.10 and §9.11 apply to the protocol. Where one of their rules is about the body of a
  request, it is about each message of a session as well.
- A model reaches a client the ordinary way: the catalogue lists the protocol for the model (§8.3),
  and the application asks for it with `roles[].protocols` (§10.3).
- An incompatible change to a definition takes a new identifier.

A service whose calls do not each resolve to one granted platform model, such as a search index or a
business system, is not a protocol in this sense. It can be offered as a connector (§8.16).

#### 9.12.1 `openai.realtime.transcription`

Live transcription over the realtime protocol of the OpenAI API [OpenAI.API]. The definition is
experimental. It does not cover voice conversation, which uses the same path.

**Path.** `GET {platform}/openai/v1/realtime` with a WebSocket upgrade. Messages are JSON objects in
text frames. The credential is sent as in §9.2, on the opening request. The response headers of §9.6
are sent on the answer to the opening request. No request header beside those of §9.1, §9.2 and the
WebSocket handshake is part of this definition.

**Query.** Only `model` and `intent`. `intent`, when present, is `transcription`. `model` is optional
and is checked when present; a platform MUST accept a request that carries it, because some SDKs
cannot open a session without it. Other parameters are refused. One of them, `call_id`, would join a
call that another registration opened on the same upstream credential.

**Messages from the caller.** The members in the table are the only ones allowed.

| `type` | Members beside `type` and `event_id` |
| --- | --- |
| `session.update` | `session.type` (MUST be `transcription`), `session.include`, and below `session.audio.input`: `format` (`type`, `rate`), `transcription` (`model`, `language`, `prompt`), `noise_reduction`, `turn_detection` |
| `input_audio_buffer.append` | `audio` |
| `input_audio_buffer.commit`, `input_audio_buffer.clear` | none |

- `session.audio.input.transcription.model` names the model. The caller MUST send it before any
  audio, also when the URL named one.
- `prompt` here is text that helps the model with names and terms. It is not a reference to a stored
  prompt (§19.17).
- A message that is not allowed is answered with an `error` event and is not relayed, and the session
  stays open. The code is `model_not_allowed` for a model that is not granted, `field_not_allowed`
  for a message type, member or `session.type` that is not listed, and `invalid_request` for a value
  the platform cannot accept, such as an unknown audio format. A grant for transcription therefore
  never opens a voice conversation.
- A message that is not a JSON object, that names a member twice, or that sends audio before a model
  is named ends the session with `invalid_request`.

```json
{ "type": "session.update",
  "session": { "type": "transcription",
    "audio": { "input": {
      "format": { "type": "audio/pcm", "rate": 24000 },
      "transcription": { "model": "dictation", "language": "da" } } } } }
```

**Messages from the upstream** are relayed. In `session.created` and `session.updated` the platform
SHOULD replace the upstream's model name with the name the caller sent. Text arrives in `delta`
events that are not taken back, and the `completed` event holds the final text. Some upstreams also
send provisional text that later events replace. A client MUST ignore event types it does not know.

**What is counted.** The unit is `audioSeconds`: the decoded bytes of every relayed
`input_audio_buffer.append`, divided by the byte rate of the audio format. Audio that is later
cleared counts too.

- The platform MUST refuse a format whose byte rate it does not know.
- Until the upstream confirms a changed format in `session.updated`, the lower of the two byte rates
  is used. The platform MUST refuse a second change while the first is unconfirmed.
- Sessions are added up as measured. A platform MUST NOT round each session up to a whole second; if
  a provider bills that way, it belongs in the operator's price.
- When the upstream reports its own usage, the platform SHOULD keep that number beside its own.
  Limits use the platform's count.

**Limits**

| Name | Meaning |
| --- | --- |
| `audioSecondsPerMonth` | `audioSeconds` per calendar month, for all sessions of the registration together |
| `concurrentSessions` | Sessions open at the same time |

Opening a session counts as one request for `requestsPerMinute`. For the bound in §9.7, the platform
reserves audio before it relays it, in slices of at most 30 seconds, from one count that all open
sessions of the registration share. A platform that cannot do so leaves `audioSecondsPerMonth` out
of the grant with `limits.unsupported`.

**Refusing and ending.** Before the upgrade, a refusal is an HTTP answer as in §9.8. The platform
SHOULD open the upstream session first, so that the upstream's refusal can also be answered that way
(§9.11). After the upgrade there is no status code. To end a session, the platform sends an `error`
event and closes with WebSocket close code 1008 and the protocol code as the reason. A client that is busy sending may
see only the close, so it reads both.

```json
{ "type": "error",
  "error": { "type": "rate_limit_error", "code": "token_limit_exceeded",
             "message": "audioSecondsPerMonth is reached for kundeservice/support-assistant (prod)." } }
```

| Code | When it ends a session |
| --- | --- |
| `token_limit_exceeded` | A limit is reached. The message names it |
| `registration_suspended`, `invalid_credential` | The registration was suspended, or the key was revoked. The bounds of §8.10 apply to open sessions |
| `invalid_request` | See above |
| `session_expired` | The platform's longest session time is reached. The client opens a new session |

A client MUST NOT reconnect by itself after `token_limit_exceeded`, `registration_suspended` or
`invalid_credential`. A session cannot be resumed; audio sent in a new session counts again.

**State at the upstream.** None that a later request can refer to.

**What must be readable.** Every message in both directions.

---

## 10. Model Roles and Platform Models

### 10.1 Three layers

| Layer | Owner | Example | Visible to |
| --- | --- | --- | --- |
| Model role | application team (well-known or own names) | `chat`, `code`, `embed`, `summary` | the app's code and the `model` field |
| Platform model | platform team, in the catalogue | `chat-eu`, `chat-small-eu`, pinned `chat-eu@2026-12` | grant, catalogue, usage, `GET /models` |
| Upstream model | provider | a provider deployment name | the platform's own configuration; and the `model` field of answers a platform relays unparsed (§9.4) |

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
`protocol.unavailable`. A platform MUST NOT translate a protocol for a model unless the model's
catalogue entry lists that protocol in `translated` (§8.3) [D9.1-4]. A client that needs the native
protocol (for `count_tokens`, beta features or thinking blocks) checks `translated`.

### 10.4 Client-side catalogue snapshots (informative)

A client MAY keep a committed snapshot of the catalogue (platform id, `catalogEtag`, per-model
protocols, geography, attestation, `deprecatedAfter`, and the last grant's resolution) to check
model roles, boundaries and protocols without a network call. A changed `catalogEtag` means the
snapshot may be stale; it is not an error. The snapshot is a client artefact and is not part of the
protocol.

### 10.5 Keeping the catalogue true (RECOMMENDED)

Upstreams retire models, change which models an account's plan covers, and differ by region and
retention option. A catalogue entry that no longer matches surfaces later as a `502` on someone
else's request. The platform SHOULD therefore check every catalogue entry against the upstream's own
model list when its configuration loads, and SHOULD refuse to start, or withdraw the entry, when the
upstream does not serve the model, does not serve it as the kind or protocol the entry states, or
does not offer the region or retention the entry publishes. It MUST NOT offer a platform model it
knows the upstream does not serve [D10.5-1]. Where the upstream publishes lifecycle data (a
deprecation or retirement date), the platform SHOULD set `deprecatedAfter` from it.

Importing a catalogue from an existing gateway rarely carries everything the protocol needs:
wildcard entries are patterns, not models, and an entry without a known geography cannot be offered
under §12.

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
| `global` | In a boundary: no restriction |
| `unknown` | In a model's `geography` and the served-geography header: the platform does not pin where the request is processed (§12.3) |
| `local` | The machine or network the platform runs on (twins, replay, local models) |

Tokens are compared case-insensitively. A set A is *within* a set B if every member of A is a
member of B or of a zone in B. `local` is within no geography but `local` and `global`. `unknown` is
within no geography but `global`.

Draft 2 used `global` also as a model's geography. A Draft 3 platform MUST NOT publish `global` as a
model's geography or send it as a served-geography value; it publishes `unknown` [D9.6-6]. A client
that receives `global` there (from a Draft 2 platform) MUST read it as `unknown`. Both are within
only a boundary that contains `global`, so no grant changes.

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
   request fails with `403 boundary_violation` [D9.8-6]. It is written to the served-geography header
   and to usage, and it MUST be the location the platform enforced for this request [D9.6-6].
4. **Fallback never crosses the boundary.** If the platform fails over to a secondary source, it
   MUST pick only one that meets the registration's boundary and attestation floor; otherwise the
   request fails.

5. **What is enforced, not what is advertised.** A model's `geography` MUST list only the places
   the platform makes the upstream process every request in: by pinning a region on the request,
   by choosing a deployment that runs only there, or because the upstream runs only there. Where
   the platform pins nothing, the geography is `["unknown"]`, whatever the upstream's catalogue
   says; a label in an upstream's model list is a claim by the upstream, not enforcement. When a
   platform model is served by more than one source, its `geography` is the union of their
   geographies and its `attestation` the weakest of theirs *(audit)*.
6. **Location members are the platform's.** A request member that selects where inference runs is
   platform-owned (§9.10). Its value MUST agree with the model's `geography` [D9.4-8, D9.6-6].

The served-geography header is the platform's own claim. The evidence is the attestation behind
each source, visible in the catalogue.

### 12.4 The data plane's own location

Prompts pass through the platform's data plane, so its location counts. `dataBoundary.dataPlane`
and `dataBoundary.dataPlaneAttestation` MUST state where the data plane runs, and a registration's
boundary MUST contain it. A platform composed of an API-management data plane or a partner-hosted
service states that service's location with its own attestation.

A data plane that runs on the caller's own machine (a twin or a replay platform started by a
developer tool) cannot name a country. It states `dataPlane: ["local"]` with
`dataPlaneAttestation: "local"`. Prompts do not leave the caller's machine on that hop, so a `local`
data plane is exempt from the containment rule above; the boundary still applies to every model the
local platform forwards to.

### 12.5 Data handling (OPTIONAL)

Retention and training use matter to an organisation as much as location. A platform MAY publish the
catalogue members `zeroRetention` and `noTraining` (§8.3). It MAY publish one as `true` only when,
for every request to that model, the platform sets the upstream's own control for it on the request
or the account, or the upstream's terms exclude it and that is recorded as `contractual` attestation
for the source *(audit)*. Like the geography, the members are the platform's claim, not independent
evidence. The request members that would undo them (`store`, cache lifetimes) are platform-owned
(§9.10). An upstream that offers such a control only on a paid plan, or only for some models, is
checked when the catalogue loads (§10.5).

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

This section concerns inference requests (`/openai`, `/anthropic`). Tool calls on `/mcp` consume no
tokens and are recorded as tool activity instead (§14.3).

Every inference request MUST be attributed to `(project, app, stage, platformModel)`, and additionally to
the **person** when the credential is a developer key. Runtime credentials (deployment keys,
workload tokens, exchanged keys) never carry a person. Usage records hold tokens (input, output,
cached input where the upstream reports it) and request counts, and for a protocol whose definition
names another unit (§9.12, added after Draft 3) the quantity in that unit. The served geography SHOULD be
recorded.

Cost and pricing are outside this protocol. *Informative:* upstreams report cost in different units
and currencies (cents as decimal strings, euros, credits), their prices are visible to the account's
administrators only, and their cost reports arrive late. A cost member in `/usage` would therefore
mislead, and native cost belongs in the platform's administrative tooling. A platform that turns a
currency budget into a token limit rounds toward fewer tokens; one that derives an upstream currency
cap from a token limit rounds the cap up (§9.7). Either way it records the price it used.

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
  "completeThrough": "2026-12-07T21:40:00Z",
  "next": null
}
```

**Completeness.** Token counts can reach the platform late: a platform that relays answers unparsed
(§4.7) may learn them only from the upstream's own usage report, which has been observed arriving
from minutes to hours late and in pieces. The members below exist so that a report with missing
tokens cannot be mistaken for a cheap period.

- `completeThrough` (timestamp, OPTIONAL; SHOULD be sent): the platform holds every token count for
  requests before this instant [D14-1].
- `unmeteredRequests` (integer, per row): the number of requests counted in `requests` whose tokens
  are not included. A platform that cannot meter every request MUST send it on every row where it is
  not 0 [D14-1].
- A request that the upstream answered, and so may have billed, but that the platform then refused
  (a served-model mismatch, §9.4; an answer refused after the fact for any reason) MUST be counted in
  `requests`, with the tokens the upstream reported or, where it reported none, in
  `unmeteredRequests` [D14-2].

**Other units** (added after Draft 3). A row MAY have the member `units`, an object from unit name to
number, for protocols whose definition names a unit (§9.12). A session is one request. A row that has
only such units sends `inputTokens` and `outputTokens` as 0. The two members above cover units as they
cover tokens: a session whose quantity is unknown is in `unmeteredRequests`, never 0 without notice.

```json
{ "app": "support-assistant", "platformModel": "transcribe-eu",
  "requests": 4, "inputTokens": 0, "outputTokens": 0, "units": { "audioSeconds": 47.6 } }
```

Visibility: a person sees their own developer usage and project-level aggregates of projects they
belong to; per-person rows of others are visible only to admins (§18).

### 14.3 GET /tool-activity (OPTIONAL)

**Why tool activity is separate from usage.** A tool call costs no tokens, so it has no place in
`/usage`, and its interesting questions are different: *who* called *what*, through which group,
with what outcome, and who approved it. Tool calls are therefore **attributed, not metered**: they
never appear in `GET /usage`, and every `tools/call` on `/mcp` (§9.9.5) is recorded here, together
with every change to the catalog, groups, grants and requests. `tools/list` is not recorded per
call. This section applies when `toolCatalog.features` contains `activity`.

```
GET /api/v1/tool-activity?connector=field-service&from=2026-12-12&limit=50
```

| Parameter | Meaning |
| --- | --- |
| `from`, `to` | Dates or timestamps; `to` exclusive |
| `connector`, `group`, `person`, `project`, `outcome` | Filters |
| `kind` | Item kinds to return (below). Without it, tool calls only; administrators MAY add `?include=changes` |
| `limit`, `cursor` | Page size, and the opaque continuation token from `next` |

```json
{ "items": [ {
  "id": "tc_01JF…", "kind": "tool.call", "at": "2026-12-12T10:01:02Z", "via": "key",
  "person": "sara.holt@tangkraft.test",
  "workload": { "project": "udvikling", "app": "coding-agent", "stage": "dev" },
  "connector": "field-service", "tool": "create_service_order",
  "outcome": "held", "approvalId": "ta_01JF…", "groups": ["service-team"],
  "durationMs": 12, "argumentsDigest": "sha256:9f2c…", "error": null } ],
  "next": null }
```

- Items are sorted newest first.
- `via` is `key` or `bearer`. `groups` lists the caller's effective groups that hold the tool.
- `outcome` is `ok` (the upstream answered with `isError: false`), `tool_error` (the upstream
  answered with `isError: true`), `held` (an approval was created or is still pending), `denied`
  (not granted, approval denied or expired, arguments too large) or `upstream_unavailable`.
- Change items carry a `kind` of `catalog.put`, `catalog.delete`, `catalog.takeover`, `group.put`,
  `group.delete`, `grant.put`, `grant.delete`, `request.created`, `request.decided`,
  `request.revoked`, `approval.decided` or `claims.overage`; tool calls carry `tool.call`.
- Items record an arguments digest (§8.20), **never** argument or result values.
- **Visibility.** An administrator sees every item. Anyone else sees items where they are the
  `person`, items on entries they own, and items whose `groups` include a group they own; change
  items follow the same rule on the entry or group they touch.

How long activity is retained is implementation-defined (§18).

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
- *Informative.* The binding names a model role, not a model, so the parameters an application sends
  must suit whichever model the role resolves to. Token-limit parameter names and reasoning budgets
  differ between models (§9.1); an application that hard-codes one parameter name can break when the
  platform team moves the role.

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

A platform at level `platform` MUST implement §6, §7.1, §7.5, §8.2–§8.11, §9 except §9.9, §11, §12
and §14 except §14.3. Governed tools (§8.14–§8.20, §9.9, §14.3) are an optional feature (§16.2).
The list of sections is the one of Draft 1, but Draft 3 adds requirements inside them (§9.10, §9.11
and the changes listed in `CHANGELOG.md`), so a Draft 2 platform may need changes to conform. Removing
a registration (§8.21) is RECOMMENDED, not required. Every level serves §9, so §9.10 and §9.11 bind
platforms at `inference` and `platform-lite` too.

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
| Governed tools | `toolCatalog` and `inference.mcp`; which parts, by `toolCatalog.features` (§19.12) | §8.14–§8.20, §9.9, §14.3 |
| MCP-native authorization | `mcpOAuth` in `toolCatalog.features`; `inference.mcp.resourceMetadata` | §9.9.1 |
| Removing a registration | `controlPlane.registrationDelete: true` (RECOMMENDED) | §8.21 |
| Data-handling claims | `zeroRetention`, `noTraining` in the catalogue | §12.5 |
| Translated protocols | `translated` in the catalogue | §8.3, §10.3 |
| Agent setup (added after Draft 3) | `agentSetup` | §8.22 |
| Realtime transcription (added after Draft 3) | `openai.realtime.transcription` in `models.protocols` | §9.12 |

### 16.3 Client classes

| Class | Implements | Example |
| --- | --- | --- |
| Inference client | §9 and §15 (reads the variables) | any application using an official SDK |
| Developer client | §6, §7.1, §8.2–§8.8, §15 | a CLI, an IDE plug-in, a local orchestrator |
| Deploying client | §6, §7.1 or §7.3, §8.6–§8.13 | a CI step, an infrastructure-as-code provider |
| Admin client | §7.5 admin, §8.5, §8.10, §8.11, §14 | the platform portal |
| Tool client | §6, §9.9, and §7.1 when it uses a person token | an MCP host, a coding agent, an application that calls tools |
| Catalog admin client | §7.5 admin, §8.14–§8.20, §14.3 | the platform portal; a declarer applying the platform team's configuration (§8.19) |

### 16.4 Conformance suite

A client-side conformance suite, runnable against any platform URL, SHOULD accompany this
specification before third parties build on it. It exercises discovery and origin rules, grants
(active, capped, denied, pending, widening), credential holder derivation, staged commit, the kill
switch bound, model resolution, error shapes and headers. For governed tools it also exercises:
discovery members and their same-origin rule; declarative writes, the normal form, entity tags and
round-trips; refusal of identity claims and of unadvertised claims; membership by claim, by person
and by workload selector, through person tokens and developer keys; that every listed tool can be
called; `tool_not_granted` and `unknown_tool`; the full `ask` cycle including single use, changed
arguments and denial; access requests including revision checks, withdrawal and revocation;
managed entries and take-over; activity without argument values; scope refusals; the 5-second bound
for grants, removals and disabled connectors; that forged caller-context headers never reach an
upstream; and that a platform without governed tools answers the new paths with `404`. A suite run
should leave no state behind on the platform it tests, apart from the activity it caused; it removes
its registrations with §8.21 where the platform offers it.

Appendix C lists the rows of the data-plane part of the suite with the requirement each one tests. A
conformance probe written while this protocol was drafted implements the 37 rows written against
Draft 2, some of them still to their Draft 2 wording (Appendix C says which); the rows new in Draft 3
are specified but not yet implemented, and the fixture upstream they need does not exist yet
(Appendix A, issue 42). The probe is not the suite. What the suite needs, learned from running that
probe against real upstreams and an API-management product (these describe the suite, not
platforms):

- **Measure at the origin.** The kill switch, revocation and limits are measured on L3 at the
  platform URL, whichever platform component stands there (§5.2).
- **Provoke every code.** The suite needs to set up what each row needs: a second stage, so that
  `stage_mismatch` occurs; a stage with an approval policy, so that `registration_pending` occurs; and
  a boundary the catalogue cannot serve, so that `boundary_violation` occurs. Without them these rows
  are never judged.
- **Pace and separate.** An upstream on a small plan throttles the suite itself. The suite needs to
  pace its requests, and to tell `upstream_rate_limited` from `token_limit_exceeded`, so that upstream
  throttling is not counted as a limit result, nor as a kill-switch failure.
- **An inspecting upstream.** Rows marked *--inspect* in Appendix C can only be judged by an upstream
  that records what reaches it. The suite MAY provide one as a fixture upstream the platform is
  configured with for the run; rows marked *fixture* also need it to answer on demand (a `401`, a
  `402`, a `429`, a model it does not serve, a key that is not ready). Against a real upstream those
  rows are `n/a`, not passes.
- **Gate on the catalogue.** Rows about a protocol are gated on `models.protocols` and the
  catalogue, never on the presence of a discovery member.
- **Build requests per model.** `count_tokens` bodies carry no generation parameters; the
  token-limit parameter is chosen per model (§9.1).
- **Count only real comparisons.** A precedence row (D9.2-2) counts only when each of the two
  headers is accepted on its own; otherwise it is `n/a`.
- **Never renumber.** Row ids are cited by implementations and reports. A changed requirement keeps
  its row id; a new requirement gets a new id. A row id is a label, not a section pointer (§2.2).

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

**Open sessions (added after Draft 3).** A check made when a session opens says nothing about the
messages after it. A platform that offers a session protocol (§9.12) checks the model, the message
types and the credential's state during the session as well. Otherwise a caller could change to a
model that was never granted, or keep talking after its key was revoked.

**Agent setup (added after Draft 3).** Offering §8.22 lets a client that does not know this protocol
hold a `develop` token. Such a client can do everything in the `develop` row of §7.5, not only read
profiles (Appendix A, issue 44). The credential URL creates nothing the person could not create
directly. As with discovery, a hostile host can name a genuine issuer, client id and scope and so
obtain a token from a person who signs in. The scope rule in §8.22 does not stop it, since it binds
only an honest platform, and neither does the audience check, since the token is genuine. In the code
grant, what stops it is the person, who is shown the origin first ([ASP], §6.4), and an issuer that
both honours the `resource` parameter (issue 45) and sends `iss` [RFC9207]. Either one alone is not
enough: without `resource` the host names the genuine issuer directly, and without `iss` it forwards
the browser there from a sign-in address of its own.

None of that protects the device grant. The client id is public, so the host can start a device
sign-in itself at the genuine issuer, with the genuine `resource`, and let its own sign-in address
send the browser to the genuine verification page with the code filled in. No authorization response
reaches the client, so there is no `iss` to check. If the person approves, the host collects the
token. What is left is the verification page, which names the client and the scopes and tells the
person to stop (§8.22); a client that has said no such page should appear (§7.1); and an issuer that
refuses this client the deploy and admin scopes in both grants, or a separate client for
administration, which limits what a stolen token can do. A person who approves anyway gives the host
a `develop` token.

**Deployer bindings.** Trusting an issuer grants nothing; only an exact `(issuer, subject)` binding
does. Wildcards on approval stages are refused because CI subjects for pull requests can run
untrusted code. The exchanged token names one project and one stage.

**Holder derivation.** Clients cannot choose whether a key is a developer or a deployment key, so a
developer cannot mint a key without a person attached, and a pipeline cannot mint one that looks
personal.

**Inert until approved.** Credentials minted while pending are refused on L3. A deploy cannot
smuggle a working production credential past approval, and widening an approved grant creates a
revision rather than taking effect.

**Kill switch.** Suspension is checked on every request with a bounded cache (§8.10), by a platform
component, before the request reaches an upstream. Platforms must not rely on identity-provider role
removal, which does not revoke issued tokens, nor on deleting the upstream credential, which some
upstreams apply late and some cannot pause at all.

**Key handling.** Keys are returned once and stored hashed by every platform component that stores
them; an API-management product used as the origin that keeps its keys retrievable is the one
exception, under the conditions of §8.8.1. Keys must be distinguishable from JWTs. Deployment keys belong in a secret store; deployment
state that may be cached and restored by CI jobs (including pull-request jobs) must hold at most a
credential id and expiry. No credential header of the caller reaches an upstream, and a platform key
reaches no upstream at all (§5.2, §9.2). An upstream credential kept per platform key is derived or
encrypted; when its platform key is revoked or expires, the platform refuses the key at once and
deletes the upstream credential soon after (§8.8.1).

**Upstream credential quotas.** Where each platform key gets its own upstream credential and the
upstream allows the operator only a few, anyone who may mint keys can use up that quota, after which
every other registration's mints fail with `503 upstream_capacity_exhausted`. §8.8.1 recommends a
cap on live keys per registration and per developer, and one upstream credential per registration
where the quota is small.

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

**Groups only.** Tool access is granted to groups (§8.14), never to a person, so that access is
designed around roles and follows them. A claim rule on a claim that identifies one person would
undo that quietly, which is why identity claims are refused as claim rules whatever a platform's
configuration says, and why individuals can only be named through `members.people`, where they are
visible as people.

**Connector sources.** A connector's `source` names an address the platform itself will fetch. Only
administrators write it, and a platform MAY restrict it further to an allow-list, because otherwise
a writer could direct the platform at internal addresses it can reach and its callers cannot.

**Tool descriptions and results are untrusted.** Tool names, descriptions, schemas and results come
from upstreams and reach models as input; a malicious or compromised upstream can try to steer a
model through them. Platforms SHOULD show people who publishes each connector. Activation is a
separate administrator step for exactly this reason: with the default `newTools: "discovered"` a
tool the upstream adds later is never published by a wildcard (§8.16.1), and `["*"]` in a grant
covers only active tools (§8.17).

**Upstream credentials and caller context.** Credential headers of the caller never reach an
upstream; the platform authenticates to upstreams with upstream credentials of its own. A platform
component may see the caller's platform key, because it is part of the platform (§5.2); that is what
lets an organisation's API-management product be the origin (§4.7 (c)). The caller-context headers
the platform sends (§9.5, §9.9.5) are informational unless the connection from the platform to the
upstream is itself authenticated, so an upstream cannot safely authorize on them alone. A caller
cannot forge the reserved keys: the platform sets them, overrides any value the caller supplied, and
removes a caller's value for a reserved key it does not set (§9.5).

**Native upstream keys.** A credential an upstream issued and accepts directly is never handed to a
client (§5.2). A client that held one could call the upstream past every control of the protocol:
the grant's model scope, the limits, the kill switch, the boundary checks and the attribution. Where
an upstream can create a key per registration, that key stays inside the platform, and the client
receives a platform key. Whether a platform could ever hand out a native key, as an explicit grant
type with its limits declared non-binding, is open (Appendix A, issue 28).

**Platform-owned members.** Request members and headers that choose a region, a retention, a price
class, a route or an attribution are refused when the caller sets them outside the platform's
policy (§9.10), and so are `anthropic-beta` values the platform has not allowed (§9.1). Without
that, a caller could move a registration's data outside its boundary or out of a retention promise
while every header still claimed the boundary held. Where registrations share an upstream
credential, they also share what the upstream stores under it; members and paths that read that
state are refused or not relayed (§9.1, §9.10 rule 7).

**Upstream answers are filtered.** Upstreams name their accounts, projects, keys, routes and request
ids in headers and bodies, and an upstream's `401` can echo the platform's masked key. The platform
removes these (§9.11) and never relays an upstream's refusal of its own credential as a refusal of
the caller's (§9.11).

**Approvals are bound to arguments.** An approval binds the caller, the tool and a digest of the
canonical arguments (§8.20), and is used once. It cannot be replayed for another call, by another
caller, or with changed arguments, and nobody can approve a call of their own.

**Owners decide at develop scope.** Owners decide access requests and tool approvals with a
develop-scoped token (§7.5), although §7.5 otherwise keeps approval to `admin`. The difference is
deliberate. An owner's decision widens access only to an entry or group that owner already answers
for; it never creates or approves a registration, mints a key or binds a deployer; it is recorded;
and an administrator can remove the owner. Requiring `admin` instead would make ownership
decorative and push every request to the platform team, which is the bottleneck groups exist to
remove. Writes to the catalog, groups and grants remain `admin`.

**`managedBy` is not authorization.** The manager guards against accidents: a portal editing an
entry the next configuration apply would overwrite, or two declarers fighting over one entry. Any
administrator can send any manager string, so `managedBy` cannot keep an administrator out and
should not be relied on to.

**Usernames can be reused.** `members.people` matches a username, which an identity provider may
give to another person later. Platforms SHOULD record the subject matched for each listed username
and show it to administrators (§8.14.2).

**Developer keys carry old claims.** A developer key resolves to its person with the claims last
observed for them (§9.9.2). Removing a role at the identity provider therefore takes effect for
that key only when the person next signs in or the key expires; to cut a person's tool access at
once, revoke their developer keys (Appendix A, issue 22).

**Transport.** `http` is allowed only on loopback. Twins with `http` URLs therefore cannot be
reached across a network.

**Upstream secrets.** A platform implementation necessarily holds every upstream credential, or the
identity that obtains one. Partner implementations are therefore trusted code; this protocol does not
protect against the platform itself. Where an upstream accepts federated or managed identity, the
platform SHOULD use it instead of a stored secret *(audit)*; the details are open (Appendix A,
issue 36).

**Upstream credential strategies (informative).** How a platform holds its upstream credentials is
its own choice and is not visible on L3, except through how long a new key takes to become usable
(§8.8.1) and through the error codes of §9.7 and §9.11. Four strategies are known to work:

| Strategy | What it is | Trade-offs (measured live unless marked *docs* or *emulated*) |
| --- | --- | --- |
| shared | One upstream credential for every registration | Simplest. The platform counts every limit itself (§9.7); the upstream's usage and limits are per operator, not per registration |
| pool | Several upstream credentials, chosen per request | Spreads one account's budget over keys; rotation through the pool was measured live. *Emulated, recommended:* a credential the upstream refuses (`401`, `402`, a `429` scoped to that key) is skipped for a while, and a `429` scoped to the whole account is not retried on another key of the same account, because it would only be refused again |
| per registration | An upstream credential, or an upstream container such as a project, per registration or per platform key | Lets the upstream separate usage, and sometimes limits and model scope. Upstreams differ widely: one creates keys with a monthly money cap but no model scope and no pause, and allows 20 keys per account; one creates keys inside projects with a spend limit and a model allow-list, but projects can only be archived, not deleted; one cannot create keys at all, only deactivate and reactivate them; *docs:* some bind a key to an identity whose policies decide its scope, and put the container in the request URL |
| federated | No stored secret; the platform obtains short-lived upstream tokens from an identity it has | Removes the secret, not the need for §9.10 and §9.11 |

**Upstream controls are defence in depth.** An upstream's model allow-list, spend cap or key
deletion can back up the platform's checks; they cannot replace them (§8.7 rule 6, §8.10). Two traps
were measured: an empty allow-list can mean "every model", so a platform never creates an upstream
credential with an empty list; and changing a list reached existing credentials only after more than
a minute.

**Upstream objects.** A platform that creates objects at an upstream (keys, projects, identities,
attribution profiles) SHOULD record each by the upstream's own id, SHOULD label it where the upstream
allows, and SHOULD reconcile its records against the upstream when it starts *(audit)*. It MUST NOT
adopt an existing upstream object because its name matches *(audit)*: upstream names are not unique,
and adopting by name can hand one registration another's credential. Some objects cannot be deleted,
only archived or left orphaned, so a platform plans for their accumulation; §8.21 gives it an event on
which to release them.

**Upstream administrative credentials.** A credential that manages an upstream's keys or reads its
usage SHOULD be optional, separate from the credentials used for inference, never used on the data
plane, and never copied into developer tooling or local configuration that tooling writes. Some
upstreams' administrative keys cannot call inference at all, which keeps the separation honest.

---

## 18. Privacy Considerations

**Personal usage.** Developer-key usage is attributed to a person and is personal data. A platform
that issues developer keys MUST define a retention period for per-person usage, MUST restrict
per-person rows to the person and administrators, and SHOULD aggregate or delete them after the
retention period.

**Caller context.** `developer` is sent as a header for developer keys to platform components and
replay platforms, and to another upstream only where the operator has explicitly configured that
upstream to receive caller context (§9.5). That a model service processes data for the operator
under a data-processing agreement is not such a configuration: most commercial model APIs are
contracted that way, and a username would then reach all of them by default. Wherever it leaves
the platform components, platforms SHOULD send a pseudonymous identifier rather than an e-mail
address.

**Attribution to upstreams.** Every attribution member of a surface (§19.17) is platform-owned,
whether or not the platform uses it (§9.10 rule 3). Where a platform uses one, the value names the
registration, never a person, and SHOULD be an opaque reference, so that the upstream's reports
reveal neither people nor project names. A caller's value is refused or removed, so a caller cannot
use an attribution member to name a person to a third party, nor set an identifier that the upstream
would hold against the operator's account.

**Recorded scenarios contain personal data.** A recording client writes real prompts and completions
to files, usually committed to a source repository. Those prompts routinely contain names, e-mail
addresses, customer data and secrets that a developer pasted while testing. Implementations of
recording clients SHOULD redact secrets by default, SHOULD replace caller-context values with
variables, and SHOULD warn before writing. This draft defines no redaction of personal data, and
projects that permit recording should treat scenario folders as containing personal data (Appendix
A, issue 2).

**Logs.** Platforms SHOULD NOT log prompt or completion bodies by default. Where they do, the
retention, access and geography of those logs fall under the same data boundary as the requests.

**Tool activity.** Tool activity (§14.3) records who called which tool, through which groups, and
the outcome. It records an arguments digest, never argument or result values. There is one
exception, stated here so that it is not missed: a call held for approval (§8.20) keeps its **full
arguments**, bounded in size, visible only to the caller and the deciders, and deleted when the
approval is consumed, denied or expires; an approver cannot otherwise know what they approve.
Per-person activity of others is visible only to administrators, to owners of the entry concerned,
and to owners of a group the item was attributed to. How long activity is kept is
implementation-defined; a platform SHOULD define and publish a retention period for it, as it must
for per-person usage.

**Usernames to tool upstreams.** `/mcp` sends the person's username to the upstream as the
caller-context key `user` (§9.5). The advice for `developer` above applies: platforms SHOULD send a
pseudonymous identifier where the upstream does not need the address, and SHOULD NOT connect
upstreams that are not data processors under the platform's agreements.

**Observed claims.** To evaluate claim rules for developer keys, a platform keeps the configured
claims of each person it has seen (§9.9.2). These are personal data; the platform SHOULD keep only
the claim names listed in `toolCatalog.claims`.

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

The agent-setup URLs (§8.22, added after Draft 3) use the L2 codes, and also `model_not_allowed` and
`credential_not_ready`.

| Code | Status | Surface | Meaning |
| --- | --- | --- | --- |
| `invalid_credential` | 401 | L3, L2 | §9.8, §5.6; on `/mcp` §9.9.1 |
| `scope_required` | 403 | L2 | The token lacks the required scope (RFC 6750 §3.1 `insufficient_scope`) |
| `model_not_allowed` | 403 | L3 | §9.4 |
| `boundary_violation` | 403 | L3 | §12.3 |
| `registration_pending` | 403 | L3, L2 | §8.7 |
| `registration_suspended` | 403 | L3, L2 | §8.10 |
| `stage_mismatch` | 403 | L3, L2 | Credential or token used on another stage or project |
| `deployer_not_bound` | 403 | L2 (on L1 as `invalid_grant`, §7.3) | §7.3, §8.11 |
| `app_owned_elsewhere` | 403 | L2 | §8.6 |
| `not_a_member` | 403 | L2 | §8.6, §8.18 |
| `recording_not_allowed` | 403 | L2 | §13.2 |
| `vault_target_taken` | 403 | L2 | §8.13 |
| `not_found` | 404 | L2 | Unknown or invisible project, app or credential |
| `unknown_stage` | 404 | L2 | §11 |
| `conflict` | 409 | L2 | Duplicate project id |
| `workload_bound_elsewhere` | 409 | L2 | §8.12 |
| `revision_changed` | 409 | L2 | §8.10, §8.18, §8.20 |
| `invalid_request` | 422 on L2; 400 on `/openai` and `/anthropic`; 400, 405, 413, 415 on `/mcp` | L2, L3 | Malformed body or identifier; on `/openai` and `/anthropic` also a duplicate `model` or other platform-owned member (§9.4, §9.10); on `/mcp` a refusal before JSON-RPC (§9.9.1) |
| `field_not_allowed` | 400 | L3 | A platform-owned or model-selecting member with a value the platform does not allow (§9.4, §9.10) |
| `upstream_rate_limited` | 429 | L3 | §9.7 |
| `upstream_budget_exhausted` | 503 | L3 | §9.7 |
| `credential_not_ready` | 503 | L3 | §8.8.1 |
| `model_unavailable` | 502 | L3 | §9.4, §9.11 |
| `upstream_capacity_exhausted` | 503 | L2 | A mint or a resume failed because the upstream allows the operator no further credentials (§8.8.1, §8.10) |
| `too_many_credentials` | 429 | L2 | The registration or the developer already holds the most live keys the platform allows (§8.8.1) |
| `holder_mismatch` | 422 | L2 | §8.8.1 |
| `deployer_subject_not_exact` | 422 | L2 | §8.11 |
| `token_limit_exceeded` | 429 | L3 | §9.7 |
| `session_expired` | — | L3 (in an open session, §9.12; added after Draft 3) | The platform's longest session time is reached |
| `managed_elsewhere` | 409 | L2 | The entry has another manager; problem member `managedBy` (§8.19) |
| `already_member` | 409 | L2 | §8.18 |
| `request_not_pending` | 409 | L2 | The access request or tool approval is no longer pending (§8.18, §8.20) |
| `precondition_failed` | 412 | L2 | `If-Match` or `If-None-Match` failed (§8.19) |
| `claim_not_allowed` | 422 | L2 | §8.14.2 |
| `member_kind_unsupported` | 422 | L2 | §8.14.2 |
| `source_type_unsupported` | 422 | L2 | §8.16 |
| `tool_name_invalid` | 422 | L2 | §8.16.1 |
| `grant_target_unknown` | 422 | L2 | §8.17, §8.18 |
| `upstream_unavailable` | 502 on L2, `/openai` and `/anthropic`; on `/mcp` in a tool result or `data.code` | L2, L3 | §8.8.1, §8.10, §8.16.2, §9.9.6, §9.11 |
| `unknown_tool` | — | L3 (`/mcp`, JSON-RPC `data.code`) | §9.9.6 |
| `tool_not_granted` | — | L3 (`/mcp`, JSON-RPC `data.code`) | §9.9.6 |
| `approval_required` | — | L3 (`/mcp`, tool result `_meta`) | §9.9.5 |
| `approval_denied` | — | L3 (`/mcp`, tool result `_meta`) | §9.9.5 |
| `arguments_too_large` | — | L3 (`/mcp`, tool result `_meta`) | §8.20 |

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
| `openai.realtime.transcription` | OpenAI Realtime, transcription sessions (§9.12.1, added after Draft 3) |

Further values by registration, each with a protocol definition (§9.12).

### 19.6 Model kinds

`chat`, `embedding`, `transcription` (§9.12, added after Draft 3). Further values by registration.

### 19.7 Grant reason codes

| Code | Meaning |
| --- | --- |
| `limits.capped` | A requested limit was reduced to policy |
| `limits.unsupported` | A requested limit kind is not enforced by this platform and is absent from `limits` (§8.7 rule 6) |
| `limits.platform-only` | Informational: the platform counts this limit itself; no upstream credential mirrors it (§9.7) |
| `limits.upstream-shared` | Informational: the upstream throttles the operator's account as a whole; the limits are ceilings, not reservations (§8.7 rule 6) |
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
`auth.scopes`. Governed tools add no scope (§7.5).

### 19.10 Catalog entry kinds

| Value | Meaning |
| --- | --- |
| `connector` | An upstream tool source and its published tools (§8.16) |
| `dataPackage` | Reserved. No semantics in this version (Appendix A, issue 19) |

### 19.11 Membership rule kinds

| Value | Meaning |
| --- | --- |
| `person` | An explicit username (`members.people`) |
| `claim` | An identity-provider claim value (`members.claims`) |
| `workload` | A registration selector (`members.workloads`) with `holder` `deployment` (default), `developer` or `*` |
| `request` | Only as `matchedBy.kind`: an approved membership request (§8.18) |

### 19.12 Tool-catalog features

| Value | Offers |
| --- | --- |
| `claimMembers` | Claim rules (§8.14.2) |
| `workloadMembers` | Workload selectors (§8.14.2) |
| `askPolicy` | The policy `ask` and tool approvals (§8.20) |
| `accessRequests` | Access requests (§8.18) |
| `activity` | Tool activity (§14.3) |
| `managedBy` | Managed entries (§8.19) |
| `mcpOAuth` | OAuth protected-resource metadata on `/mcp` (§9.9.1) |

### 19.13 Connector source types

| Value | Meaning |
| --- | --- |
| `mcp` | An MCP server reached over the streamable HTTP transport |
| `openapi` | Reserved. An HTTP API described by an OpenAPI document |

### 19.14 Access-request kinds

`grant`, `membership` (§8.18).

### 19.15 Tool policies

| Value | Meaning |
| --- | --- |
| `direct` | A granted call runs at once |
| `ask` | Each call is held until approved, and runs once (§8.20) |

Connector `newTools` values (§8.16.1), in the same registry:

| Value | Meaning |
| --- | --- |
| `discovered` | Default. A tool the upstream adds later stays unpublished until an administrator names it |
| `active` | A tool the upstream adds later is published on the next refresh, with policy `ask` unless the upstream marks it read-only |

### 19.16 MCP `_meta` keys

| Key | Where | Value |
| --- | --- | --- |
| `ai-platform/connector` | each tool in `tools/list` | The connector id |
| `ai-platform/policy` | each tool in `tools/list` | `direct` or `ask` |
| `ai-platform/approval` | a tool result; a retried `tools/call` request | `{code, approvalId, approvalUrl, expiresAt}` in a result; `{approvalId}` in a request (§9.9.5) |
| `ai-platform/error` | a tool result | `{code}` (§9.9.6) |

`inference.mcp.credentials` values are `key` and `bearer`; `workload` is reserved (§6.3).

### 19.17 Platform-owned request members

Members that §9.10 applies to on each surface. Member names are those of the OpenAI API and the
Anthropic Messages API [OpenAI.API] [Anthropic.Messages]; a platform also applies §9.10 to members a
gateway or provider adds to these surfaces when it knows them. The *policy* column is an example of
what a platform may choose, not a requirement, except that rules 3, 4 and 7 of §9.10 bind the
attribution, account and stored-state rows whatever the policy.

| Surface | Member | Class | Example policy |
| --- | --- | --- | --- |
| `openai.responses` | `store` | retention | `false`, added when absent (the upstream may store by default) |
| `openai.responses` | `background` | retention | only `false` |
| `openai.responses` | `previous_response_id`, `conversation`, `prompt` | retention | refused unless the upstream credential serves one registration (§9.10 rule 7): they read state stored at the upstream |
| `openai.chat`, `openai.responses` | `service_tier` | price | `auto` or `default` |
| `openai.chat` | `store` | retention | only `false` |
| `openai.chat` | `data_sources` (an extension of one provider's Chat Completions) | data access | refused: the upstream would query an index or database the caller names |
| `openai.chat`, `openai.responses` | `user`, `safety_identifier` | attribution | a caller's value refused or removed; set by the platform only to an opaque registration reference (§9.10 rule 3) |
| `anthropic.messages` | `inference_geo` | location | set by the platform from the model's `geography`; any other value refused |
| `anthropic.messages` | `speed` | price | only the standard speed |
| `anthropic.messages` | `service_tier` | price | `auto` or `standard_only` |
| `anthropic.messages` | `user_profile_id`, `metadata.user_id` | attribution | a caller's value refused or removed (§9.10 rule 3) |
| `anthropic.messages` | header `anthropic-beta` | location, retention, price, data access (per value) | allow-list, empty by default; an allowed list relayed unchanged (§9.1) |
| all | headers `openai-organization`, `openai-project`, `anthropic-workspace-id` | account | never relayed |
| all | header `anthropic-user-profile-id` | attribution | refused or removed. One provider reads it on its OpenAI-compatible surface as well, where it ignores the body member |

Further values by registration. A gateway's routing members (fallback model lists, provider order,
provider options) are of class routing and fall under §9.4 whatever their names.

### 19.18 Data-plane response headers

| Header | Value | Reference |
| --- | --- | --- |
| `{prefix}project`, `{prefix}app`, `{prefix}stage` | The registration charged | §9.6 |
| `{prefix}limit` | `tokensPerMinute`, `tokensPerMonth`, `requestsPerMinute`, or a limit a protocol definition names (§9.12) | §9.7 |
| `{prefix}model` | The platform model the request resolved to | §9.4 |
| `{prefix}token-count` | `estimate` | §9.1 |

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
- **[RFC9207]** Meyer zu Selhausen, K. and D. Fett, "OAuth 2.0 Authorization Server Issuer Identification", RFC 9207, March 2022. Normative only for the code grant in §7.1 and §8.22 (added after Draft 3).
- **[RFC9457]** Nottingham, M., Wilde, E. and S. Dalal, "Problem Details for HTTP APIs", RFC 9457, July 2023.
- **[RFC3339]** Klyne, G. and C. Newman, "Date and Time on the Internet: Timestamps", RFC 3339, July 2002.
- **[OpenAI.API]** OpenAI, "API Reference" (Chat Completions, Responses, Embeddings, Models, error objects), https://platform.openai.com/docs/api-reference.
- **[Anthropic.Messages]** Anthropic, "Messages API", "Count tokens", "Models" and "Errors", https://docs.anthropic.com/en/api/messages.
- **[MCP]** "Model Context Protocol" specification, revisions 2025-03-26, 2025-06-18 and 2025-11-25, https://modelcontextprotocol.io/specification.
- **[JSON-RPC]** JSON-RPC Working Group, "JSON-RPC 2.0 Specification", https://www.jsonrpc.org/specification.
- **[ASP]** "Agent Setup Protocol", version 1 draft as of 21 December 2026, identified by `https://agentsetupprotocol.com/rel/agent-setup/v1`, https://agentsetupprotocol.com. Normative only for the optional §8.22 (added after Draft 3).
- **[RFC8785]** Rundgren, A., Jordan, B. and S. Erdtman, "JSON Canonicalization Scheme (JCS)", RFC 8785, June 2020.

### 20.2 Informative references

- **[OIDC.Discovery]** Sakimura, N., Bradley, J., Jones, M. and E. Jay, "OpenID Connect Discovery 1.0".
- **[RFC9728]** Jones, M.B., Hunt, P. and A. Parecki, "OAuth 2.0 Protected Resource Metadata", RFC 9728, April 2025.
- **[RFC9396]** Lodderstedt, T., Richer, J. and B. Campbell, "OAuth 2.0 Rich Authorization Requests", RFC 9396, May 2023.
- **[RFC6648]** Saint-Andre, P., Crocker, D. and M. Nottingham, "Deprecating the "X-" Prefix and Similar Constructs in Application Protocols", RFC 6648, June 2012.
- **[ISO3166-1]** ISO, "Codes for the representation of names of countries and their subdivisions – Part 1: Country code".
- **[ClaudeCode.Gateway]** Anthropic, "Claude Code: LLM gateway configuration" and "Model configuration", https://code.claude.com/docs.
- **[GitHub.OIDC]** GitHub, "About security hardening with OpenID Connect" (subject claim formats).

---

## Appendix A. Open issues

These questions are open in this draft, except where an issue is marked closed: a closed issue
keeps its number and says which change closed it. Where the editors lean one way, the issue carries
their current recommendation.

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
9. **Anthropic-to-OpenAI translation**. *Closed in Draft 3 by the catalogue member `translated`
    (§8.3, §10.3).* Platforms built against Draft 2 showed that a translating gateway is common, not
    rare, and that clients need to know, because `count_tokens`, beta headers and thinking blocks
    depend on it. Translation is now advertised per model and protocol rather than in discovery.
10. **Third-party adoption and the conformance suite**. Draft 3 states what the suite needs (§16.4)
    and lists its data-plane rows (Appendix C). Still open: who publishes and maintains the suite,
    and whether its inspecting fixture upstream should itself be specified, so that every
    implementation can be configured with the same one.
11. **MCP surface.** *Closed in Draft 2 by §9.9.* Draft 1 reserved `inference.mcp` and
    `{platform}/mcp` without specifying them. Draft 2 specifies the surface as an optional feature,
    governed by the tool catalog (§8.14–§8.20), with `inference.mcp` advertising it (§6.3).
12. **Caller-context prefix.** RFC 6648 discourages `x-` prefixes. Should a neutral default (for
    example `ai-platform-`) be RECOMMENDED? The prefix is advertised in discovery, so a platform can
    choose another without breaking clients. Draft 3 settled the other half of this question, to
    whom the headers go (§9.5): platform components and replay platforms, and other upstreams only
    by explicit configuration per upstream. Only the prefix remains open.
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
19. **Data packages.** Whether governed data (datasets, documents, query endpoints) should become
    catalog entries of kind `dataPackage`, with the same groups, catalog grants and access requests
    as connectors. *Recommended: yes; the kind is reserved (§19.10) so that the model need not
    change when it arrives.*
20. **Ask by elicitation.** Whether a call with policy `ask` should also be satisfiable within the
    session, through MCP elicitation where the host supports it, instead of hold and retry (§9.9.5).
    *Recommended: later; hold and retry works with stateless transports and every host.*
21. **MCP-native authorization.** Whether a platform MUST offer OAuth protected-resource metadata
    [RFC9728] on `/mcp`, so that MCP hosts can sign in by themselves. *Recommended: SHOULD,
    advertised as the feature `mcpOAuth` (§9.9.1).*
22. **Claims behind a key.** A developer key carries a person but no token, so claim rules use the
    person's last observed claims (§9.9.2). Should the protocol set a maximum age for them?
    *Recommended: the stage's developer-key lifetime.*
23. **Developer-key principals.** A developer key resolves to the person **and** the workload, and
    the effective groups are their union (§9.9.2). Should it be their intersection, or the person
    only?
24. **Resources and prompts.** Whether `/mcp` should also aggregate MCP resources and prompts from
    connectors, under the same grants.
25. **Workload tokens on `/mcp`.** This version refuses them (§9.2). Should a workload token
    resolve, through its workload binding, to its registration as a workload principal?
    *Recommended: yes, advertised as the credential `workload` in `inference.mcp.credentials`.*
26. **A non-person declarer.** Catalog, group and grant writes need `admin` (§7.5), and admin
    tokens are not stored, so a configuration pipeline in CI cannot apply declarations (§8.19).
    Should a deploy-scoped token, through a deployer binding, be allowed to write entries whose
    `managedBy` that binding names? *Recommended: yes, limited to that manager string.*
27. **Project squatting in workload selectors.** A workload selector names a project by id
    (§8.14.2), and may name one that does not exist yet. Where projects are self-service, a person
    could create a project of that name and mint developer keys in it. The default `holder:
    "deployment"` keeps such developer keys from matching, but selectors with `holder` `developer`
    or `*` remain exposed. Should selectors bind to an immutable project identifier instead?
    A review of a tool-gateway implementation against Draft 2 reached the same point: the gateway
    cannot see projects, so it cannot refuse a selector that names an unknown one.
28. **Native upstream keys as a grant type.** §5.2 forbids handing a client an upstream's own key,
    because the client could then bypass the grant, the limits, the kill switch and the attribution.
    An organisation may still want it for a tool that only speaks to the provider directly. Should
    an explicit grant type `native` exist? Its preconditions would be at least: the grant's limits
    are declared non-binding, revoking or suspending the registration deletes the upstream key, the
    platform states that per-request attribution and boundary checks are lost, and approval is
    required. *Recommended: not in 1.0.*
29. **Request members not yet covered.** §19.17 lists top-level members, one attribution member one
    level down (`metadata.user_id`) and the `anthropic-beta` header. Members that affect
    retention or location but sit deeper or come from tools are not covered: cache lifetimes
    (top-level and nested in content blocks), `include` options that return stored data, hosted
    server-side tools in `tools[]` (web search, code execution, MCP servers the upstream calls),
    container and MCP-server members, and the rest of `metadata`. A platform can pin top-level ones today
    (§9.10). Should §19.17 grow a syntax for nested members and tool types, and which of them
    should be platform-owned by default?
30. **Upstreams not yet measured.** The upstream strategies of §17 were drawn from four providers
    measured live, an API-management product and a routing proxy. Upstreams whose keys inherit the
    policies of an identity, whose container id sits in the request path, or whose budgets are set
    per model and container rather than per key fit the strategies on paper. They should be run
    before 1.0, and §9.7, §9.11, §12.5 and §17 revisited if one shows a refusal or a data-handling
    control the text does not name.
31. **Best-effort grants.** A grant is all or nothing per model role (§8.7 rule 1). Should a request
    be able to say `bestEffort`, so that the platform grants the model roles it can and denies the
    others, instead of the client issuing one request per model role?
32. **Shape consistency on L2.** Projects are created with `POST` (§8.5) and apps with `PUT` (§8.6);
    and `POST /projects` answers `409 conflict` for an id that exists but is not visible to the caller,
    which reveals that it exists, while `GET` answers `404` (§8.4). Should project creation be a `PUT`,
    and should `409` be limited to ids the caller can see?
33. **One model-entry shape.** `GET /models` on L2 (§8.3) and `GET {openai}/models` on L3 (§9.3) list
    models in different shapes. Should L3 entries carry an optional `ai_platform` object with the
    catalogue members, so a client needs one parser?
34. **Test hooks.** Implementations that offer a test-only way to approve a device-flow sign-in
    without a person make automated suites possible. Should the protocol name such a hook, so that
    suites can rely on it, or keep it implementation-defined and require that it never be enabled on
    a platform whose `platform.instance` is `prod`?
35. **A person token without the delegated scope on `/mcp`.** §9.2 makes a three-segment value that
    is not a person token `401 invalid_credential`, including a valid token from the right issuer
    that lacks the develop scope. RFC 6750 §3.1 answers insufficient scope with `403`, and at least
    one implementation answers `403 scope_required` there. Which should it be? *Recommended:
    `403 scope_required` for a token that is valid but lacks the scope, `401` for everything else.*
36. **Keyless upstream credentials.** §17 recommends federated or managed identity toward upstreams
    that accept it. Some upstreams need an administrative step at the provider (creating a service
    identity and a federation rule) that only an organisation administrator can perform. Should the
    protocol say anything about how a platform reports that its upstream credential is federated, for
    example as attestation?
37. **Sign-in endpoints in discovery when sign-in is not brokered.** Clients currently obtain the
    device and token endpoints from the issuer's metadata when `auth.brokered` is false, and MUST
    ignore them in discovery (§6.4 rule 4). That is an anti-spoofing rule: a discovery document from
    a cloned repository cannot send a person to a look-alike sign-in page. Implementations asked for
    the endpoints to be always present, for clients without an OIDC library. *Recommended: keep rule
    4; a client that needs the endpoints fetches the issuer's metadata.*
38. **Relaxing the same-origin rule.** Letting a client call an upstream gateway directly, with the
    platform as control plane only, was considered and not proposed (Appendix D): it would move every
    requirement of §9 to a party that does not implement the protocol. Topology (c) (§4.7) now has a
    live run behind it; whether it removes the reason to ask is open.
39. **Pinned names in the catalogue.** A pin appears in `pins` (§8.3) only while it resolves to the
    same upstream as the unpinned name. When the unpinned name moves, the pin drops out of `pins`,
    although it still resolves, and since it is not an `id` it is then invisible in the catalogue.
    *Recommended:* list each pinned name as a catalogue entry of its own, with `deprecatedAfter`,
    and keep `pins` as a hint.
40. **Retrievable keys at an API-management origin.** §8.8.1 requires a hash of the platform key
    in every component, and exempts an API-management product used as the origin (§4.7 (c)) that
    keeps its keys retrievable, on condition that only the control plane's management access can
    retrieve them and every retrieval is logged. The alternative, a separate subscription key per
    platform key with the platform key hashed elsewhere, would make the product something other
    than the origin. Is the exemption the right trade, or should (c) carry a weaker conformance
    label?
41. **Budget refusals have not been observed.** §9.7 classifies an upstream's budget, credit or
    quota exhaustion by meaning. While Draft 3 was written, no such refusal was captured live from
    any upstream: the status `402` was seen only from emulators, one provider documents `429
    insufficient_quota`, one routing proxy answers `422` or a configurable `429`, one
    API-management product documents `403` for its monthly quota, and the spend caps of two
    providers were never seen to bite. The classification should be checked against live refusals
    before 1.0.
42. **The fixture upstream.** Rows marked *fixture* in Appendix C need an upstream that answers
    `401`, `402`, `429`, a budget refusal, a model it does not serve, a mismatched served model
    and a key that is not ready, on demand. No such fixture exists yet, so those rows are specified
    but cannot yet be judged by any suite. It is a prerequisite of the suite (§16.4).
43. **Keys of a removed project member** (added after Draft 3). §8.10 says that removing a group
    membership at the identity provider is not revocation, and no section says what happens to a
    person's developer keys when they are removed from the *project* on the platform itself. The
    keys then work until they expire, up to twelve hours in the examples. Agent setup (§8.22) makes
    it matter more, because more people hold such keys. *Recommended:* removal from the project
    revokes the person's developer keys in it within the bound of §8.10.
44. **A narrower scope for agent setup** (added after Draft 3). An [ASP] client needs to read profiles
    and fetch one kind of credential, and `develop` allows more (§7.5). A fourth scope value would
    contain a careless client better, but every operator would have to register it and every person
    consent to it. *Recommended:* `develop` until a platform reports a need.
45. **Issuers that refuse `resource`** (added after Draft 3). §6.4 rule 5 requires the `resource`
    parameter on every token request. One large identity provider documents an error for a request
    that carries it, and documents a newer authorization-server profile that expects it to equal the
    identifier URI registered for the API. In the examples here the resource is the platform's
    `https` origin while the audience and scopes use an `api://` URI, which such a profile may not
    accept. A broker (§7.2) can translate; a client that talks to the issuer directly, as in §8.22,
    cannot. Should the rule yield where the issuer refuses the parameter, or should the platform's
    registered identifier URI equal its platform id? This should be tested against live issuers.
46. **Protocols of providers without a surface here** (added after Draft 3). §9.12 can add paths below
    `/openai` and `/anthropic`. A provider with an API of its own needs a base path and often its own
    key header, and its SDK may use several protocols from one base URL. *Recommended:* one base per
    provider surface, announced in discovery with its key headers, and in the same change every
    protection that names `/openai` and `/anthropic` today (§9.4, §9.5, §9.10, §9.11, §14.1) is
    extended to all surfaces. To be decided with the first such protocol.
47. **Sessions that mix prices** (added after Draft 3). A voice conversation uses audio and text, in and
    out, at very different prices, so one limit in tokens does not bound what it costs. Should limits
    be set per kind of token, or should a grant be able to say that a private budget applies, without
    its amount? To be decided with a definition for voice conversation.
48. **Publishing runnable agents** (added after Draft 3). A platform may also be able to run agents,
    but a client cannot ask which. The model catalogue (§8.3, §9.3) is not the place: it lists what
    can be called, while an agent is a program with a version, a sign-in of its own and a place it
    runs. A list would need, per agent: kind, version, ready or why not, usable models, options
    (such as effort), where it runs and how isolated that is, and which protocol starts it. Parts
    exist elsewhere. At least one open-source control plane for coding
    agents gives its own clients each agent's state, sign-in, version and models. No format the editors have read covers the whole
    list. Does it belong here, as an optional feature with its own discovery member, or in a separate
    protocol? *Recommended:* first a small read-only list, shown only to callers who may start the
    agents, with option names from existing work, and no new protocol for starting an agent or
    holding a session.
49. **A platform as another platform's upstream** (added after Draft 3). §2.3 defines an upstream as a
    service that does not enforce this protocol, but a conforming platform can stand there too. Four
    questions: (a) how is the first platform registered at the second, and can usage be split by
    origin (§14)? (b) May the first platform trust the second's geography
    header, and does its data-plane statement include the second's location (§9.6, §12.4)? (c) What
    does it answer when the second refuses with `boundary_violation` or `token_limit_exceeded`, which
    §9.11 does not clearly cover? (d) How are two platforms that point at each other detected?
    *Recommended:* at least one registration and key per pair of platforms and stage; when several
    registrations share that key, members that use stored state are refused (§9.10 rule 7). The
    narrower boundary applies, and both locations are stated. A boundary refusal becomes
    `502 model_unavailable`, a per-minute limit `429 upstream_rate_limited`, a spent month
    `503 upstream_budget_exhausted` (§9.7). Operators avoid loops; a hop count can come later.
50. **Identity of an unattended client** (added after Draft 3). A client that runs without a person,
    and that nobody can reach from the internet, can call models with a stored key, or with a
    workload token (§7.4, §8.12), which needs an issuer the platform trusts. A person's sign-in
    (§7.1) is the wrong identity for a machine, and pipeline token exchange (§7.3, §8.11) gives the
    right to deploy. OAuth Client ID Metadata Documents, an IETF draft, offer another way: the
    client id is an `https` URL of a document with the client's public key, and the client signs with a private key it never shares. Only the document needs a public address. It proves who
    calls and grants nothing, and whoever hosts the document can replace the key. Should a workload
    binding accept such a client id? *Recommended:* a stored key or a workload token for now. If
    added, the client still needs a binding to one registration, and a changed key needs a new
    approval.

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
                         │     /openai/v1  /anthropic  /mcp   L3 data plane (+ tools)     │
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
| MCP host or agent (governed tools) | yes | device flow, or none with a developer key | catalog, groups and access requests, as the person | `/mcp` only (§9.9) |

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
                     │       (valid on L3 from readyAt    │
                     │        once the grant is active)   └── replaced key revoked after keyOverlap
                     └── deploy failed: no commit; the old key keeps working
```

### B.5 From model role to upstream

```
  app code            grant (per registration)      platform catalogue          model source
  model: "chat"  ───▶ chat → chat-eu           ───▶ chat-eu = deployment   ───▶ provider's own
                      (boundary EU checked here)     in Sweden, attested        identifier
                                                     "discovered"               (not part of the
                                                                                 protocol, §9.4)
```

The application only ever sees the model role. The operator can point `chat` at another platform
model; on stages that require approval that change is logged and may need approval (§8.7 rule 5).

## Appendix C. Conformance rows

The rows of the data-plane part of the conformance suite (§16.4), with the requirement each one
tests. A row id is `D` followed by a section number and a sequence number; the section is the one
the row was first written for, and later rows may test a requirement that lives elsewhere. Ids are
stable labels: a changed requirement keeps its id, and a new one gets a new id (§2.2, §16.4). *Method*: **plain** rows run
against any platform URL; **--inspect** rows need an upstream that records what reaches it;
**fixture** rows need an upstream that also answers on demand. Against a real upstream, --inspect
and fixture rows are `n/a`. *Draft 3*: what changed since the rows were first written against
Draft 2.

| Row | Level | Method | Requirement | Draft 3 |
| --- | --- | --- | --- | --- |
| D6.3-1 | MUST | plain | `inference.anthropic` is present if and only if `anthropic.messages` is in `models.protocols`; a grant's `inference` echo lists `anthropic` only when a granted model role speaks Messages (§6.3, §8.7) | new |
| D6.3-2 | MUST | plain | Where a catalogue exists, `models.protocols` is exactly the union of the catalogue's `protocols` (§6.3) | new |
| D8.21-1 | SHOULD | plain | With `controlPlane.registrationDelete: true`, removing a registration answers `204`, after which its keys are `401` within 10 s; without it, `405` with `Allow` (§8.21) | new |
| D9.1-1 | MUST | plain | No data-plane path redirects (§9.1) | |
| D9.1-2 | MUST | plain | `count_tokens` is served; for a model whose `translated` lists `anthropic.messages`, an estimate is accepted (§9.1) | gated on the catalogue, not on discovery |
| D9.1-3 | MUST | plain, --inspect | `anthropic-version` reaches the upstream unchanged; an `anthropic-beta` list whose values are all allowed reaches it unchanged, and one with a value outside the allow-list is `400 field_not_allowed` (§9.1) | rescoped: `anthropic-beta` is allow-listed, no longer relayed whatever its value |
| D9.1-4 | MUST | fixture | A protocol is translated only for a model whose `translated` lists it (§10.3) | new |
| D9.1-5 | SHOULD | plain | An estimated `count_tokens` answer carries `{prefix}token-count: estimate` (§9.1) | new |
| D9.1-6 | MUST | plain, --inspect | A request on a path below `/openai` or `/anthropic` that §9.1 does not list is `404` in the native shape and does not reach the upstream (§9.1) | new |
| D9.2-1 | MUST | plain | A key is accepted in every header the applicable `keyHeaders` lists (§9.2, §6.3) | per surface when a surface has its own `keyHeaders` |
| D9.2-2 | MUST | plain | With different values in two credential headers, `Authorization` is used (§9.2) | counts only when each header is accepted on its own; otherwise `n/a` |
| D9.2-3 | MUST | plain | An unknown key is `401 invalid_credential` (§9.2) | |
| D9.2-4 | MUST | --inspect | No credential header of the caller reaches the upstream (§9.2) | |
| D9.2-5 | MUST | plain | `keyHeaders` (global and per surface) lists exactly the header names the origin accepts: every listed one works, an unlisted credential header does not (§6.3) | new |
| D9.2-6 | MUST | --inspect | Exactly one credential reaches the upstream, and it is not the platform key, nor a credential the client could use at the upstream itself (§5.2, §9.2) | new |
| D9.3-1 to D9.3-3 | MUST | plain | `GET {openai}/models` answers the caller's grant, nothing more (§9.3) | |
| D9.3-4 | MUST | plain | `GET {anthropic}/v1/models` answers in the Anthropic list shape (§9.3) | gated on the catalogue, not on discovery |
| D9.3-5, D9.3-6 | MUST | plain | It is limited to Messages models and honours `limit` (§9.3) | |
| D9.4-1 to D9.4-3 | MUST | plain | Model resolution: a granted role resolves, a granted platform model passes, anything else is `403 model_not_allowed` (§9.4) | |
| D9.4-4, D9.4-5 | SHOULD | plain | The response's `model` is the value the caller sent, streamed and not (§9.4) | also pass when `{prefix}model` carries the resolved platform model (D9.4-9) |
| D9.4-6 | MUST | plain | A body with a duplicate `model` member is `400 invalid_request`, on every data plane (§9.4) | new |
| D9.4-7 | MUST | plain, --inspect | A model-selecting body member (a fallback list, provider options) whose value is outside the platform's policy is `400 field_not_allowed`; no model-selecting member or header changes the served model (§9.4) | new |
| D9.4-8 | MUST | plain, --inspect | Members of §19.17 with a value outside the platform's policy are `400 field_not_allowed`; a caller's attribution member is refused or never reaches the upstream, whether or not the platform uses attribution; account headers never reach the upstream; a location value agrees with the catalogue (§9.10, §12.3) | new |
| D9.4-9 | SHOULD | plain | When the response's `model` differs from what was sent, `{prefix}model` carries the resolved platform model (§9.4) | new |
| D9.4-10 | SHOULD / MUST | fixture | A served model that differs from the one asked for, other than an alias or dated snapshot of it, is `502 model_unavailable`; a stream on which the mismatch is found after relaying began ends with the surface's error event (§9.4) | new |
| D9.5-1 to D9.5-3 | MUST | --inspect | Reserved keys and context keys are sent, a caller's reserved key is overridden, and a caller's reserved key the platform does not set (`user`, `connector`) is removed (§9.5) | judged toward a replay platform, a platform component, or an upstream the operator configured to receive caller context; `n/a` otherwise. Removal of `user` and `connector` is new |
| D9.5-4 | MUST | --inspect | `developer` does not reach an upstream that the operator has not configured to receive caller context (§9.5) | new |
| D9.6-1 to D9.6-5 | MUST | plain | The geography and registration headers are on every successful answer, `GET models`, Messages and streams (§9.6) | |
| D9.6-6 | MUST | plain | The geography header is within the model's catalogue `geography`, `unknown` when that is `["unknown"]`, and never `global`; no catalogue `geography` is `global` (§9.6, §12.1, §12.3) | new |
| D9.7-1 | MUST | plain | A reached limit is `429 token_limit_exceeded`, whichever platform component counted, and so is a mirror's refusal (§9.7) | covers limits counted by any platform component and refusals by an upstream credential that mirrors a limit |
| D9.7-2 | MUST | plain | With `Retry-After` in seconds (§9.7) | |
| D9.7-3 | SHOULD | plain | And `{prefix}limit` naming the limit (§9.7) | |
| D9.7-4 | MUST | plain | A reached `requestsPerMinute` is `429 token_limit_exceeded` with `{prefix}limit: requestsPerMinute` when the header is sent (§9.7) | new |
| D9.7-5 | MUST | fixture | An upstream's throttling `429` (one that names no quota or spend limit, on a credential that mirrors no limit) is `429 upstream_rate_limited`, never `token_limit_exceeded` (§9.7) | new |
| D9.7-6 | MUST | fixture | An upstream's budget refusal (the fixture sends a `402` and a `429` naming a quota) is `503 upstream_budget_exhausted` with `Retry-After` and without `{prefix}limit` (§9.7) | new |
| D9.7-7 | MUST | plain | Many parallel requests from a registration just under a limit exceed it by no more than the bound the platform's reservation or concurrency limit gives (§9.7) | new |
| D9.8-1 to D9.8-3 | MUST | plain | Native error shapes with the protocol code; `model_not_allowed` on both surfaces (§9.8) | |
| D9.8-4 | MUST | plain | A suspended registration is `403 registration_suspended` within 10 s (§8.10) | requests are paced, and an `upstream_rate_limited` answer is retried, not judged |
| D9.8-5 | MUST | plain | A revoked key is `401 invalid_credential` within 10 s (§8.8.3) | as D9.8-4 |
| D9.8-6 | MUST | plain | `boundary_violation` (§12.3) | narrowed: the suite sets up a boundary the catalogue cannot serve |
| D9.8-7 | SHOULD | fixture | An upstream `4xx` about the body is relayed in the native shape (§9.8) | |
| D9.8-8 | SHOULD | plain | Relayed response headers are within the allow-list of §9.6, and no rate-limit header describes a wider scope than the registration (§9.6, §9.7) | rescoped from a list of known upstream header names to an allow-list |
| D9.8-9 | MUST | plain | A pending registration's key is `403 registration_pending` (§8.7) | new, split from D9.8-6 |
| D9.8-10 | MUST | plain | A key used against another stage is `403 stage_mismatch` (§9.8) | new, split from D9.8-6 |
| D9.8-11 | MUST / SHOULD | fixture | Error bodies (MUST) and successful bodies and events (SHOULD) carry none of the upstream identifiers the fixture planted (§9.11) | new |
| D9.8-12 | MUST | fixture | An upstream `401` or `403` is `502 upstream_unavailable`, its body is not relayed, and it is never `invalid_credential` (§9.11) | new |
| D9.8-13 | MUST | fixture | A granted model the upstream does not serve is `502 model_unavailable` (§9.11) | new |
| D9.8-14 | MUST / SHOULD | plain | A minted key is usable from `readyAt` (or at once); before that it is `503 credential_not_ready` (SHOULD) or `401` (§8.8.1) | new |
| D9.8-15 | MUST / SHOULD | --inspect, fixture | After suspension or revocation, no request of the credential reaches the upstream (MUST); after revocation, an upstream credential kept for the key is deleted or deactivated within 10 s (SHOULD) (§8.8.1, §8.10) | new |
| D9.8-16 | MUST | fixture | A mint whose upstream credential, at an upstream the grant resolves to, cannot be created is `502` or `503`, not `201`; a failed `resume` leaves the registration suspended (§8.8.1, §8.10) | new, split from D9.8-14 |
| D9.10-1 | MUST | plain, --inspect | Over an upstream credential shared by registrations, members that read or write state stored at the upstream are refused (§9.10 rule 7) | new |
| D10.5-1 | MUST | fixture | No catalogue model is one the upstream does not serve (§10.5) | new |
| D14-1 | SHOULD / MUST | plain, fixture | `/usage` carries `completeThrough`; rows carry `unmeteredRequests` when not every request was metered (§14.2) | new |
| D14-2 | MUST | fixture | A request refused after the upstream answered it (a served-model mismatch) is counted in `requests`, with its tokens or in `unmeteredRequests` (§14.2) | new |

Requirements marked *(audit)* in the text are not observable from outside the platform; they are
checked by reviewing the implementation.

*Implementation status.* The conformance probe written while this protocol was drafted implements
the 37 rows written against Draft 2 (D9.1-1 to D9.8-8) and none of the rows marked new. Two of its
rows still judge the Draft 2 requirement: D9.8-6 also covers what D9.8-9 and D9.8-10 now test, and
D9.8-8 checks a list of known upstream header names rather than the allow-list. Its D9.1-3
expects `anthropic-beta` to be relayed whatever its value, as Draft 2 required.

## Appendix D. Considered and not adopted (informative)

Building platforms against Draft 2 raised these changes; each was considered for Draft 3 and not
adopted, mostly because the text already handled it. They are listed so that they are not reopened
without new evidence.

| Proposal | Why not |
| --- | --- |
| Extend §9.8 from headers to error bodies | Bodies were already in scope. The gap was the definition of an upstream identifier, now in §9.11 |
| State that the 10-second bound of §8.10 applies to the whole deployment | It already bound "the platform"; §5.2 now says explicitly that it applies at the platform URL, whichever component answers |
| Allow a mint to fail when the upstream credential cannot be created | Nothing forbade a failed mint. Draft 3 goes further: a mint whose key cannot become usable MUST fail (§8.8.1) |
| Say something about exchanged keys (§7.4) and upstream credentials | An exchanged key is an ordinary L3 key; nothing to add |
| Let the platform choose key values for an upstream's sake | Already allowed: `keyPrefix` may be null and the prefix is a SHOULD |
| Require paging on the model lists | Only `limit` is required (§9.3) |
| Route by platform-model names identical to the upstream's, to fix the response's `model` | An upstream that answers with a dated snapshot name defeats it (§9.4) |
| Require the geography header on errors | §9.6 requires it on success and leaves errors open; no conflict |
| Require the cached-token split in usage | §14.1 says "where the upstream reports it" |
| A metadata convention for imported catalogues | Useful, but it belongs with the import tool; §5.4's identifier rule and §10.5 do the protocol's part |
| One data plane per business unit by path | §5.2 routes by credential, not by path. A choice, not an omission |
| Relax the same-origin rule (§5.2, §6.4) so that clients call an upstream gateway directly | It would move every requirement of §9 to a party that does not implement the protocol and remove what §6.4 relies on. Topology (c) (§4.7) gets most of the benefit without it (Appendix A, issue 38) |
| Make upstream credential strategy a protocol requirement | It is not observable on L3 and varies by upstream (§17, informative) |
