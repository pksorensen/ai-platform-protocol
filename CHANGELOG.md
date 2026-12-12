# Changelog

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
