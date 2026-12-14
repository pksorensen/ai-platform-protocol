# Changelog

## Draft 3 — 2026-12-14

Learned from building platforms against Draft 2 in front of four real model services, an
API-management product and a routing proxy, and from running a conformance probe against them.
**Not purely additive**: Draft 3 adds requirements to sections every platform implements, so a
Draft 2 platform may not conform. No member changes meaning for a client, no Draft 2 section number
changes, and the contract stays `ai-platform/1` (§5.3).

New requirements a Draft 2 platform may not meet:

- §5.2: a platform key never reaches an upstream; a native upstream key is never handed to a client.
- §6.3: `credentials.keyHeaders` lists exactly the headers the origin accepts; `inference.anthropic`
  is present only when a model lists `anthropic.messages`.
- §8.7 rule 6: every member of a grant's `limits` is enforced by a platform component; a limit the
  platform does not enforce is left out with `limits.unsupported`.
- §8.8.1: every component stores only a hash of a platform key; an upstream credential per platform
  key is derived or encrypted and is deleted or deactivated when its key is revoked or expires; a key that cannot become usable is not minted;
  a key not usable at once carries `readyAt`.
- §8.10: suspension and revocation are enforced by a platform component before the upstream, never
  only by deleting the upstream credential.
- §9.1: `anthropic-version` and `anthropic-beta` reach every Messages hop.
- §9.2: exactly one credential is sent to an upstream.
- §9.4: a duplicate `model` member is `400 invalid_request`; model-selecting members are
  `400 field_not_allowed`; only the granted model is served; a stream with a detected mismatch ends
  with an error event.
- §9.5 (on `/openai` and `/anthropic`): caller context MUST go to the operator's own components and processors (Draft 2 had no
  keyword) and `developer` MUST NOT go to any other upstream.
- §9.6: the geography header is the location enforced for the request.
- §9.7: `token_limit_exceeded` whichever component counted, including `requestsPerMinute`; an
  upstream's own `429` is `upstream_rate_limited`; an exhausted operator budget is
  `503 upstream_budget_exhausted`.
- §9.8: every error case in the §9.8 table carries its protocol code; `null` is not a code.
- §9.10 (new): platform-owned request members (location, retention, price, routing, data access,
  account, attribution) are refused with `400 field_not_allowed` outside the platform's policy,
  never silently changed; attribution names the registration, never a person.
- §9.11 (new): upstream identifiers removed from error bodies; an upstream `401`/`403` is
  `502 upstream_unavailable`, never relayed and never `invalid_credential`; a model the upstream
  does not serve is `502 model_unavailable`.
- §10.3: translation only where the catalogue lists it in `translated`.
- §12.3: a model's geography is what the platform enforces per request, `unknown` when nothing is
  pinned; a location member agrees with it.
- §14.2: `unmeteredRequests` when not every request was metered.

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
- §17: native upstream keys, platform-owned members, filtered upstream answers, upstream credential
  strategies, upstream controls as defence in depth, upstream objects, administrative credentials,
  federated upstream identity. §18: caller context and attribution to upstreams.
- §19.3: new codes `field_not_allowed`, `upstream_rate_limited`, `upstream_budget_exhausted`,
  `credential_not_ready`, `model_unavailable` (L3), `upstream_capacity_exhausted` (L2);
  `invalid_request` and `upstream_unavailable` extended to `/openai` and `/anthropic`.
  §19.7: `limits.unsupported`, `limits.platform-only`, `limits.upstream-shared`. New §19.17
  platform-owned request members and §19.18 data-plane response headers.
- Appendix A: **closes issue 9** (translation, by `translated`); narrows issues 10 and 12; extends 27;
  new issues 28–38.
- New Appendix C (conformance rows: of the 37 rows written against Draft 2, 23 unchanged and 14 changed; 23 new; none renumbered) and
  Appendix D (considered and not adopted).
- Structural: new sections are appended (§4.7, §8.21, §9.10, §9.11, §10.5, §12.5, §19.17, §19.18,
  Appendices C and D); no Draft 2 section was renumbered.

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
