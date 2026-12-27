# Changelog

## Added after Draft 3 (not yet in a numbered draft)

Two optional features. They add no requirement for a platform or client that does not use them, change
no existing member, and renumber nothing. The contract stays `ai-platform/1`.

**Protocol definitions and realtime transcription** (proposed in GitHub issue #1)

- §9.12: how a further provider protocol is described so that a platform can relay it within a grant:
  paths, where the model is named, what a caller may send, what is counted, how it is refused. There
  is no neutral API per task, and price stays outside the protocol.
- §9.12.1: the first definition, `openai.realtime.transcription`, at `GET {platform}/openai/v1/realtime`.
- §8.7, §9.7: limits `audioSecondsPerMonth` and `concurrentSessions`. §14.2: optional row member
  `units`. §19.3: `session_expired`. §19.5, §19.6: the identifier and the kind `transcription`.
- Appendix A: issues 46 (providers without a surface here) and 47 (sessions that mix prices). No
  conformance rows (Appendix C) exist for §9.12 yet, and it has not been implemented in full.

**Agent setup**

- §8.22 Agent setup: a platform MAY also serve the Agent Setup Protocol, so that a client of that
  protocol can configure a person's coding agent for a project. Neither protocol requires the other.
  Advertised by the new optional discovery member `agentSetup` (§6.2, §6.3), bound by the
  same-origin rule (§5.2, §6.4 rule 3), listed in §16.2, discussed in §17.
- §7.1, §6.4 rule 4: where `agentSetup` is advertised, a client that can open a browser MAY use the
  code grant with PKCE, always with the issuer's own endpoints. The device grant is still required of
  every platform at level `platform`. The client refuses an authorization response whose `iss`
  (RFC 9207) names another issuer, and the issuer SHOULD send it (§8.22). Without it a hostile host
  can forward the browser to the genuine sign-in page and receive the code (§17). A missing `iss` is
  accepted unless the issuer's metadata says that it sends one.
- §8.22, §17, the device grant: `iss` and `resource` do not protect it, because a hostile host can
  start a device sign-in of its own with the public client id. On a platform that advertises
  `agentSetup`, the verification page names the client and the scopes and tells the person to stop if
  they did not start a device sign-in. The operator SHOULD refuse that client the deploy and admin
  scopes in this grant too, or keep administration on a separate client. A client using the code
  grant SHOULD say that no page about a device code should appear (§7.1).
- §8.22: a key that is revoked, or whose registration is removed, while it is being made is answered
  `503 credential_not_ready` with `Retry-After`. A stage profile whose id would exceed 64 characters
  is not published. The example profile has an `expires_at`.
- §8.22, hosted tools: a client turns off the tools a coding agent asks the model service to run,
  because a platform that refuses them (§9.10) refuses the whole request.
- §8.22, `expires_at` of a profile: SHOULD be a few minutes ahead, so that a client notices a
  withdrawn project while it still has a stored key.
- §19.3: a sentence on which codes the agent-setup URLs use.
- §20.1: [ASP] and [RFC9207] are normative references for this feature only.
- Appendix A: issues 43 (keys of a removed project member), 44 (a narrower scope) and 45 (issuers
  that refuse `resource`). No conformance rows (Appendix C) exist for §8.22 yet.

**Open issues only**

- Appendix A: issues 48 (publishing which agents a platform can run), 49 (a platform as another
  platform's upstream) and 50 (identity of an unattended client without a public address). They ask
  questions and add no requirement, member or conformance row.

## Draft 3 — 2026-12-14

Learned from building platforms against Draft 2 in front of four real model services, an
API-management product and a routing proxy, and from running a conformance probe against them.
**Not purely additive**: Draft 3 adds requirements to sections every platform implements, so a
Draft 2 platform may not conform, and a few requirements on clients. No member changes its wire
type, but `inference.anthropic` (required at every level in Draft 2) is now conditional, the
geography `global` is read as `unknown`, and the grant's `inference` echo lists only surfaces a
granted model role speaks (§5.3). No Draft 2 section number changes, and the contract stays
`ai-platform/1`.

New requirements a Draft 2 platform may not meet:

- §5.2: a platform key never reaches an upstream; a native upstream key is never handed to a client.
- §6.3: `credentials.keyHeaders` lists exactly the headers the origin accepts; `inference.anthropic`
  is present if and only if `anthropic.messages` is in `models.protocols` (Draft 2 required it at
  every level); `models.protocols` is the union of the catalogue's protocols.
- §8.7 rule 6: every member of a grant's `limits` is enforced by a platform component, within the
  overshoot bound of §9.7; a limit the platform does not enforce is left out with
  `limits.unsupported`; an upstream credential's cap is never the enforcement. The `inference` echo
  lists only surfaces a granted model role speaks.
- §8.8.1: every component stores only a hash of a platform key (an API-management origin that keeps
  keys retrievable is exempt under conditions); an upstream credential per platform key is derived
  or encrypted, SHOULD be deleted within 10 s of revocation and MUST be deleted at the next
  reconciliation after revocation or expiry; a key that can never become usable is not minted
  (judged only on upstreams the grant resolves to); a key not usable at once carries `readyAt`,
  SHOULD within 30 s; SHOULD cap live keys where each gets an upstream credential.
- §8.10: suspension and revocation are enforced by a platform component before the upstream, never
  only by deleting the upstream credential; a `resume` that cannot recreate upstream credentials
  fails and leaves the registration suspended.
- §8.21 (where offered): advertised by `controlPlane.registrationDelete`; `405` carries `Allow`; a
  recreated registration continues the period's consumption.
- §9.1: `anthropic-version` reaches every Messages component and upstream unchanged;
  `anthropic-beta` is platform-owned and allow-listed (Draft 2 relayed it whatever its value);
  paths §9.1 does not list are `404` and never relayed.
- §9.2: exactly one credential is sent to an upstream.
- §9.4: a duplicate `model` member is `400 invalid_request` on every data plane; model-selecting
  members outside the platform's policy are `400 field_not_allowed`; only the granted model is
  served (judged modulo the upstream's aliases); a stream with a detected mismatch ends with the
  surface's error event.
- §9.5 (on `/openai` and `/anthropic`): caller context MUST go to platform components and replay
  platforms (Draft 2 had no keyword); to any other upstream only by explicit operator configuration
  for that upstream, a data-processing agreement not being such configuration; `developer` MUST NOT
  go elsewhere; `user` and `connector` are reserved on every surface and a caller's value is removed.
- §9.6: the geography header is the location enforced for the request, never `global`.
- §9.7: limits are counted per `(project, app, stage)` by a platform component, never delegated to
  an upstream credential; the overshoot is bounded (reservation or concurrency limit);
  `token_limit_exceeded` whichever component counted, including `requestsPerMinute` and a mirror's
  refusal; upstream refusals are classified by meaning: an exhausted operator budget (whatever the
  status) is `503 upstream_budget_exhausted`, any other `429` is `upstream_rate_limited`.
- §9.8: every error case in the §9.8 table carries its protocol code; `null` is not a code.
- §9.10 (new): platform-owned request members and headers (location, retention, price, routing,
  data access, account, attribution) are refused with `400 field_not_allowed` outside the
  platform's policy, never silently changed, also not by operator configuration; every attribution
  member is platform-owned whether or not the platform uses it, and names the registration, never a
  person; stored-state members are refused over a credential shared by registrations.
- §9.11 (new): upstream identifiers removed from error bodies; an upstream `401`/`403` is
  `502 upstream_unavailable`, never relayed and never `invalid_credential`; a model the upstream
  does not serve is `502 model_unavailable`.
- §10.3: translation only where the catalogue lists it in `translated`.
- §10.5: a platform model the upstream is known not to serve is not offered.
- §12.1, §12.3: a model's geography is what the platform enforces per request, `unknown` when
  nothing is pinned, never `global`; a location member agrees with it.
- §14.2: `unmeteredRequests` when not every request was metered; a request refused after the
  upstream answered it is still counted.

New client requirements:

- §5.3: an L3 error code the client does not know is handled by its HTTP status.
- §8.8.1, §8.9: a deploying client does not start a workload with a key, nor commit it, before its
  `readyAt`; a developer tool waits likewise.
- §9.4: a response `model` that differs from the one sent is not an error.
- §12.1: a `global` geography from a Draft 2 platform is read as `unknown`.

Reference implementation status (the Agentics hosting kit, releases 0.4.0 and 0.5.0, the latter
being the compliance-fields branch), so that nobody reads the measured kit as already conformant. Known failures
against Draft 3:

- Upstream refusals are answered with the right status but with `code: null` (D9.7-5, D9.7-6,
  D9.8-1, D9.8-12, D9.8-13): `upstream_rate_limited`, `upstream_budget_exhausted`,
  `model_unavailable`, `upstream_unavailable` and `credential_not_ready` are not yet emitted on L3.
- Discovery always lists `inference.anthropic` (D6.3-1).
- A mint always answers `201` and never carries `readyAt`; upstream credentials are created after
  the key is saved (D9.8-14, D9.8-16).
- A detected served-model mismatch on a stream is logged, not ended with an error event (D9.4-10),
  and its request is not counted (D14-2); `completeThrough` and `unmeteredRequests` are not sent
  (D14-1).
- An unenforced `requestsPerMinute` is reported as `limits.capped` rather than left out with
  `limits.unsupported`, and there is no per-minute request counter (D9.7-4); limits are counted per
  registration record, not per `(project, app, stage)`; the overshoot is not bounded (D9.7-7).
- Upstream credentials chosen by the upstream are stored unencrypted (§8.8.1, audit).
- Unpinned Anthropic models must be declared `global`, and the geography header then says `global`
  (D9.6-6).
- The emulator relays `anthropic-beta` whatever its value, and the gateway's beta allow-list is
  empty, meaning every value, by default (D9.1-3).
- The conformance probe implements only the 37 Draft 2 rows (Appendix C).

Fixed in kit release 0.5.0 (the compliance-fields branch): the §19.17 members (`store`,
`background`, `previous_response_id`, `conversation`, `prompt`, `service_tier`, `data_sources`,
`inference_geo`, `speed`) are judged on both data planes; their refusal carries
`field_not_allowed`; a duplicate `model` is `400 invalid_request` on the full data plane as well as
the passthrough plane, and a ruled member named twice is `invalid_request`; the attribution members
`user`, `safety_identifier`, `metadata.user_id` and Anthropic's `user_profile_id` are removed on
both data planes (the passthrough plane deletes them as a byte edit), never refused, whatever the
operator configures; Vercel's routing members (`providerOptions.gateway`, `models`, `provider`,
`provider_options`) and LiteLLM's fallbacks are refused with `field_not_allowed` instead of removed; a caller's `user` and `connector`
caller-context headers are removed; an operator cannot configure the removal or unchecked relay of
a member the baseline rules.

Additions and other changes:

- Terminology (§2.3): platform component, upstream (a model service or, on `/mcp`, a tool server;
  §9.10 and §9.11 concern model services), upstream credential, upstream identifier,
  platform-owned member. §1.2 principle 2, §3, §10.1 and B.5 no longer say the upstream model is
  never visible: a platform that relays answers unparsed may leave it in `model` (§9.4), and should
  then send `{prefix}model`.
- §2.2: bracketed conformance-row ids and *(audit)* marks after requirements; example model families
  are fictional (`example-chat-1`), replacing real model names in §8.3, §8.7 and §9.8.
- New §4.7 (informative): deployment topologies (a) full front, (b) thin passthrough, (c) the
  organisation's API-management product as the origin; (b) is conformant only toward upstreams
  without caller-controlled routing.
- §6.3: optional per-surface `keyHeaders`; the version segment is stated for each base URL.
- §8.3: optional `translated`, `zeroRetention`, `noTraining`; `geography` may be `["unknown"]`.
- §8.7: `context` is not a channel to third-party upstreams; `limits` is what is enforced.
- §8.10: informative note on multi-instance key caches.
- New §8.21: `DELETE …/stages/{s}` removes a registration (RECOMMENDED; `405` where not offered).
- §9.1: `count_tokens` MAY be an estimate for a translated model (`{prefix}token-count: estimate`);
  informative note on per-model token-limit parameters.
- §9.6: relayed response headers SHOULD follow an allow-list; wider-scope upstream rate-limit
  headers SHOULD NOT be relayed (§9.7).
- §15.5: informative note that a binding names a model role, so request parameters must suit any
  model the role resolves to.
- New §10.5: check the catalogue against the upstream at start; set `deprecatedAfter` from upstream
  lifecycle data.
- §12.1: new geography token `unknown`; a model geography `global` reads as `unknown`. §12.4: a
  `local` data plane. New §12.5: data-handling claims.
- §14.1: informative note on cost units; §14.2: `completeThrough`.
- §16.1: the MUST list is unchanged but now binds Draft 3 requirements inside it. §16.2: new rows.
  §16.4: what the suite needs (measure at the origin, provoke every code, pace, inspecting fixture
  upstream, gate on the catalogue, never renumber rows).
- §2.2: `{prefix}` defined; row ids are stable labels, not section pointers.
- §4.7 (c): the measured product's limits listed (key propagation, retrievable keys, per-instance
  counters and a `403` quota, no `model` echo on streams).
- §17: native upstream keys, platform-owned members, filtered upstream answers, upstream credential
  strategies (pool failover marked as emulated), upstream controls as defence in depth, upstream
  credential quotas, upstream objects, administrative credentials, federated upstream identity;
  "an upstream MUST NOT authorize on caller context" became informative. §18: caller context and
  attribution to upstreams.
- §19.3: new codes `field_not_allowed`, `upstream_rate_limited`, `upstream_budget_exhausted`,
  `credential_not_ready`, `model_unavailable` (L3), `upstream_capacity_exhausted`,
  `too_many_credentials` (L2);
  `invalid_request` and `upstream_unavailable` extended to `/openai` and `/anthropic`.
  §19.7: `limits.unsupported`, `limits.platform-only`, `limits.upstream-shared`. New §19.17
  platform-owned request members and §19.18 data-plane response headers.
- Appendix A: **closes issue 9** (translation, by `translated`); narrows issues 10 and 12; extends 27;
  new issues 28–42 (39 pinned names, 40 retrievable keys at an API-management origin, 41 budget
  refusals never observed live, 42 the fixture upstream).
- New Appendix C (conformance rows: of the 37 rows written against Draft 2, 22 unchanged and 15
  changed; 31 new; none renumbered) and Appendix D (considered and not adopted).
- Structural: new sections were added without renumbering (§4.7, §8.21, §9.10, §9.11, §10.5,
  §12.5, §19.17, §19.18, Appendices C and D), several of them in the middle of the document.

## Draft 2 — 2026-12-12

Adds **governed tools** as an optional feature. Every addition is an optional member or an
optional path, no Draft 1 section number changes and no Draft 1 member changes meaning, so the
contract stays `ai-platform/1` and the `platform` level's MUST list is unchanged.

- **Closes issue 11** (MCP surface): `{platform}/mcp` is specified in the new §9.9, and
  `inference.mcp` in discovery is now an object describing it (§6.2, §6.3).
- New §4.6, Flow 5: an agent using governed tools (informative).
- New §8.14 groups and membership (person, claim and workload rules; identity claims refused as
  claim rules), §8.15 the tool catalog, §8.16 connectors (activation snapshot and `newTools`),
  §8.17 catalog grants, §8.18 access requests, §8.19 declarative and conditional writes and managed
  entries (`managedBy`), §8.20 tool approvals (per call, bound to an RFC 8785 argument digest).
- New §9.9 the MCP surface: stateless streamable HTTP, `key` and `bearer` credentials, principals,
  exposed tool names, methods, `tools/call` with hold-and-retry approval, errors.
- New §14.3 tool activity (`GET /tool-activity`): tool calls are attributed, not metered.
- Discovery: new member `toolCatalog` with `features`, `kinds`, `claims` and `sourceTypes`, so
  clients adapt to what a platform offers; §6.4 rule 3 covers its URLs.
- Changed text: §1.2 and §3 (people call L3 through `/mcp`), §1.3 (connector sources are not
  specified), §2.3 (new terms), §4.1, §5.3 (compatibility of additions), §5.5 (`managedBy` problem
  member), §7.5 (owners decide requests and approvals at develop scope), §8.1 (endpoint table,
  pagination on `/tool-activity`), §9.1, §9.2 (person tokens on `/mcp`), §9.5 (reserved keys
  `user` and `connector`), §9.6, §9.8, §14.1 (scoped to inference), §16.1–§16.4, §17, §18,
  §19.3 (new codes), §20 ([MCP], [JSON-RPC], [RFC8785], [RFC9728]), Appendix B.
- New proposed registries §19.10–§19.16: catalog entry kinds (`dataPackage` reserved),
  membership rule kinds, tool-catalog features, connector source types, access-request kinds, tool
  policies, MCP `_meta` keys.
- `ownerGroups` may name a group that does not exist yet; it makes no one an owner until the group
  exists, and deleting a group leaves the ids that name it as written (§8.14.1). A declarer's pass
  therefore works on an empty platform whatever the order of connectors and groups (§8.19).
- `/mcp` refusals before JSON-RPC: an unsupported `MCP-Protocol-Version` is `400 invalid_request`
  (§9.9.1), and `400`, `405`, `413` and `415` carry `invalid_request` (§9.8, §19.3).
- New open issues 19–27 in Appendix A.
- Editorial: §18 referred to a non-existent "Appendix C, issue 2"; it now reads Appendix A.

## Draft 1 — 2026-12-07

First draft published for comment. Discovery (L0), sign-in (L1), control plane (L2)
and data plane (L3); conformance levels inference, platform-lite and platform; 18
open issues in Appendix A.
