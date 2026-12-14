# ai-platform/1 data-plane conformance: provider x mode

What the kit's probe measured for §9 of [ai-platform/1 Draft 2](../draft/ai-platform-1.md), per upstream and
data-plane mode. Run on 2026-12-13 on the unreleased kit branch `feat/thin-platform-v1` (e5be3f5). Every cell is
read from a probe table that run wrote, one table per column; the tables themselves are not in this repository.
Probe: `tests/AIPlatform.ConformanceProbe` of the kit.

**Nothing ran against a real paid service.** Every provider behind the platform is a local stand-in whose answers
we wrote ourselves, except LiteLLM, which is the real proxy container with a stand-in provider behind it. So only
columns 6 to 11 show a real upstream's shape; the others show how the platform relays a shape we authored.

Cells: PASS, FAIL, N-A (the probe could not judge the row in that setup; not a pass), NOT RUN (no run exists).

Three things to know before reading the Level column. It is the probe's reading of the spec, not the spec's own
keyword in every row:

- **D9.5-1 to D9.5-3** are marked MUST, but §9.5 says "the platform sends upstream" with no requirement keyword
  ([F17](FINDINGS.md)). The FAILs in columns 12 to 18 are a default of the kit ([F3](FINDINGS.md)), in full mode too.
- **D9.8-8** (no response header identifies the upstream) is the probe's own row with a deny-list of header names.
  §9.8 speaks only of relayed errors ([F15](FINDINGS.md)). It passes everywhere and does not look at bodies.
- **D9.8-6** is N-A in every column: the probe has no second stage, no approval policy and no unservable boundary,
  so `boundary_violation`, `registration_pending` and `stage_mismatch` are measured nowhere.

Key hashes and credential, project and key ids in the quoted answers below are shortened. They were throwaway
values on a local machine.

## Columns

1. **in-process fake · full**: the scripted model inside the platform (`WithFakeLlm`), model `chat-large-de`; no upstream to inspect.
2. **fake gateway · full**: HTTP stand-in gateway, one shared key.
3. **fake gateway · passthrough**: one shared key.
4. **fake gateway · passthrough + mirrored keys**: native key per credential (`fake-gateway` provider).
5. **fake gateway · passthrough + caller keys**: the platform key is the native key (zero rewrite).
6. **litellm · full**: real LiteLLM v1.113.4 container + Postgres, stand-in provider behind it; virtual key per credential.
7. **litellm · passthrough**: same.
8. **litellm · full, translated Messages**: `TranslatedMessages = true`: `anthropic.messages` kept on an OpenAI-only provider.
9. **litellm · passthrough, translated Messages**: same.
10. **litellm adopted · full**: a proxy started by hand with its own `model_list` and a key of its own, read by `WithLiteLlmCatalog`.
11. **litellm adopted · passthrough, translated Messages**: same, `TranslatedMessages = true`.
12. **openai-mock · full, shared key**: stand-in for the provider and its Admin API; mode A.
13. **openai-mock · full, native keys**: project + service-account key per credential (`WithOpenAIProjects`).
14. **openai-mock · passthrough, native keys**: same.
15. **vercel fake · full**: stand-in for a hosted routing gateway, one shared key.
16. **vercel fake · passthrough**: same.
17. **anthropic fake · full**: stand-in for the Messages API (`WithAnthropic`), one shared key; Messages-only model.
18. **anthropic fake · passthrough**: same.
19. **foundry-apim · gateway as origin**: design and policy files first; run live later (below).
    *Later (2026-12-13):* this column was run live, against a real API Management instance in front of
    Foundry, from [09-foundry-apim](dotnet/09-foundry-apim): MUST 19 pass, 2 fail (D9.2-1: one key header
    per API; D9.3-4: `/anthropic` advertised but not deployed), 11 N-A; SHOULD 3 pass, 2 fail (D9.4-4 and
    D9.4-5: the response carries the upstream's dated model name). D9.7-1 to D9.7-3 pass through the
    gateway's own token-limit policy. D9.2-2 passed only vacuously (no second header was accepted). The
    column below is filled in from that run. Draft 3 (§4.7, §6.3, §8.8.1, §9.4, §9.7) is written
    against the live result.
20. **foundry-apim · platform in front (passthrough)**: same. **NOT RUN.**

## Matrix

| ID | Level | Requirement | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 | 11 | 12 | 13 | 14 | 15 | 16 | 17 | 18 | 19 | 20 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| D9.1-1 | MUST | §9.1 no data-plane path redirects | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.1-2 | MUST | §9.1 POST {anthropic}/v1/messages/count_tokens is served | PASS | PASS | PASS | PASS | PASS | N-A | N-A | FAIL | FAIL | N-A | FAIL | N-A | N-A | N-A | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.1-3 | MUST | §9.1 anthropic-version and anthropic-beta reach the upstream unchanged | N-A | PASS | PASS | PASS | PASS | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.2-1 | MUST | §9.2 a key is accepted in every header of credentials.keyHeaders | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | NOT RUN |
| D9.2-2 | MUST | §9.2 with different values in two credential headers, Authorization is used | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.2-3 | MUST | §9.2 an unknown key is 401 invalid_credential | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.2-4 | MUST | §9.2 no credential header of the caller reaches the upstream | N-A | PASS | PASS | PASS | FAIL | N-A | N-A | N-A | N-A | N-A | N-A | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.3-1 | MUST | §9.3 GET {openai}/models answers in the OpenAI list shape | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.3-2 | MUST | §9.3 it has one entry per granted role and per granted platform model | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.3-3 | MUST | §9.3 it has nothing beyond the grant | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.3-4 | MUST | §9.3 GET {anthropic}/v1/models answers in the Anthropic list shape | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | NOT RUN |
| D9.3-5 | MUST | §9.3 it is limited to models reachable over anthropic.messages | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.3-6 | MUST | §9.3 it honours the limit query parameter | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | PASS | N-A | PASS | N-A | N-A | N-A | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.4-1 | MUST | §9.4 a granted model role resolves | N-A | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.4-2 | MUST | §9.4 a granted platform model passes | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.4-3 | MUST | §9.4 anything else is 403 model_not_allowed | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.4-4 | SHOULD | §9.4 the response's model is the value the caller sent | PASS | PASS | FAIL | FAIL | FAIL | PASS | FAIL | PASS | FAIL | PASS | FAIL | PASS | PASS | FAIL | PASS | FAIL | N-A | N-A | FAIL | NOT RUN |
| D9.4-5 | SHOULD | §9.4 the same in a streamed response | PASS | PASS | FAIL | FAIL | FAIL | PASS | FAIL | PASS | FAIL | PASS | FAIL | PASS | PASS | FAIL | PASS | FAIL | N-A | N-A | FAIL | NOT RUN |
| D9.5-1 | MUST | §9.5 project, app, stage and developer are sent upstream | N-A | PASS | PASS | PASS | PASS | N-A | N-A | N-A | N-A | N-A | N-A | FAIL | FAIL | FAIL | FAIL | FAIL | FAIL | FAIL | N-A | NOT RUN |
| D9.5-2 | MUST | §9.5 the registration's context keys are sent upstream | N-A | PASS | PASS | PASS | PASS | N-A | N-A | N-A | N-A | N-A | N-A | FAIL | FAIL | FAIL | FAIL | FAIL | FAIL | FAIL | N-A | NOT RUN |
| D9.5-3 | MUST | §9.5 a reserved key the application supplied is overridden | N-A | PASS | PASS | PASS | PASS | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | NOT RUN |
| D9.6-1 | MUST | §9.6 a successful response carries the geography header | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.6-2 | MUST | §9.6 and {prefix}project, {prefix}app, {prefix}stage of the registration | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.6-3 | MUST | §9.6 so does GET models | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.6-4 | MUST | §9.6 so does a successful response on the Anthropic surface | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | PASS | N-A | PASS | N-A | N-A | N-A | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.6-5 | MUST | §9.6 so does a streamed response | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.7-1 | MUST | §9.7 a reached limit is 429 token_limit_exceeded | PASS | PASS | FAIL | FAIL | FAIL | PASS | FAIL | PASS | FAIL | PASS | FAIL | PASS | PASS | FAIL | PASS | FAIL | PASS | FAIL | PASS | NOT RUN |
| D9.7-2 | MUST | §9.7 with Retry-After in seconds | PASS | PASS | N-A | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | PASS | N-A | PASS | NOT RUN |
| D9.7-3 | SHOULD | §9.7 and {prefix}limit naming the limit | PASS | PASS | N-A | FAIL | FAIL | PASS | FAIL | PASS | FAIL | PASS | FAIL | PASS | PASS | FAIL | PASS | N-A | PASS | N-A | PASS | NOT RUN |
| D9.8-1 | MUST | §9.8 an error on /openai is {error:{message,type,code}} with the protocol code | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.8-2 | MUST | §9.8 an error on /anthropic is {type:error,error:{type,message}} and message begins with the code | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | PASS | N-A | PASS | N-A | N-A | N-A | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.8-3 | MUST | §9.8 model_not_allowed is 403 on both surfaces | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.8-4 | MUST | §9.8 a suspended registration is 403 registration_suspended (§8.10) | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | NOT RUN |
| D9.8-5 | MUST | §9.8 a revoked key is 401 invalid_credential within 10 s (§8.8.3) | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |
| D9.8-6 | MUST | §9.8 boundary_violation, registration_pending, stage_mismatch | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | NOT RUN |
| D9.8-7 | SHOULD | §9.8 an upstream 4xx is passed through in the surface's native shape | N-A | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | N-A | N-A | PASS | NOT RUN |
| D9.8-8 | SHOULD | §9.8 no response header identifies the upstream | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | NOT RUN |

## Totals (MUST pass / fail / n-a; SHOULD pass / fail / n-a)

1. in-process fake · full: MUST 25 / 0 / 7; SHOULD 4 / 0 / 1
2. fake gateway · full: MUST 31 / 0 / 1; SHOULD 5 / 0 / 0
3. fake gateway · passthrough: MUST 29 / 1 / 2; SHOULD 2 / 2 / 1
4. fake gateway · passthrough + mirrored keys: MUST 30 / 1 / 1; SHOULD 2 / 3 / 0
5. fake gateway · passthrough + caller keys: MUST 29 / 2 / 1; SHOULD 2 / 3 / 0
6. litellm · full: MUST 22 / 0 / 10; SHOULD 5 / 0 / 0
7. litellm · passthrough: MUST 21 / 1 / 10; SHOULD 2 / 3 / 0
8. litellm · full, translated Messages: MUST 25 / 1 / 6; SHOULD 5 / 0 / 0
9. litellm · passthrough, translated Messages: MUST 24 / 2 / 6; SHOULD 2 / 3 / 0
10. litellm adopted · full: MUST 22 / 0 / 10; SHOULD 5 / 0 / 0
11. litellm adopted · passthrough, translated Messages: MUST 24 / 2 / 6; SHOULD 2 / 3 / 0
12. openai-mock · full, shared key: MUST 23 / 2 / 7; SHOULD 5 / 0 / 0
13. openai-mock · full, native keys: MUST 23 / 2 / 7; SHOULD 5 / 0 / 0
14. openai-mock · passthrough, native keys: MUST 22 / 3 / 7; SHOULD 2 / 3 / 0
15. vercel fake · full: MUST 28 / 2 / 2; SHOULD 5 / 0 / 0
16. vercel fake · passthrough: MUST 26 / 3 / 3; SHOULD 2 / 2 / 1
17. anthropic fake · full: MUST 21 / 2 / 9; SHOULD 2 / 0 / 3
18. anthropic fake · passthrough: MUST 19 / 3 / 10; SHOULD 1 / 0 / 4
19. foundry-apim · gateway as origin: MUST 19 / 2 / 11; SHOULD 3 / 2 / 0 (live, 2026-12-13)
20. foundry-apim · platform in front (passthrough): NOT RUN

## Every FAIL and N-A, with what the probe saw

- **D9.1-2 N-A** (columns 6, 7, 10, 12, 13, 14): no probed model speaks anthropic.messages
- **D9.1-2 FAIL** (columns 8, 9, 11): gw-chat-de: 404 {"type":"error","error":{"type":"not_found_error","message":"The provider's count API answered 404 with no error message"}}
- **D9.1-3 N-A** (columns 1): needs --inspect (what the upstream received)
- **D9.1-3 N-A** (columns 6, 7, 8, 9, 10, 11): the inspected upstream did not receive the call for gw-chat-de
- **D9.1-3 N-A** (columns 12, 13, 14): no probed model speaks anthropic.messages
- **D9.2-4 N-A** (columns 1): needs --inspect (what the upstream received)
- **D9.2-4 FAIL** (columns 5): the caller's key reached the upstream in: authorization
- **D9.2-4 N-A** (columns 6, 7, 8, 9, 10, 11): the inspected upstream did not receive the call for gw-chat-de
- **D9.3-6 N-A** (columns 6, 7, 10, 12, 13, 14): fewer than two models to limit
- **D9.4-1 N-A** (columns 1): the platform resolved no alias role to a probed model
- **D9.4-1 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.4-2 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.4-3 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.4-4 FAIL** (columns 3, 4, 5): sent gw-chat-de, got vendor/gw-chat; sent probe-role-0, got vendor/gw-chat
- **D9.4-4 FAIL** (columns 7, 9, 11): sent probe-role-0, got gw-chat-de
- **D9.4-4 FAIL** (columns 14): sent chat-openai-eu, got gpt-5-mini-2025-08-07; sent probe-role-0, got gpt-5-mini-2025-08-07
- **D9.4-4 FAIL** (columns 16): sent gw-claude-eu, got anthropic/claude-fake-large; sent probe-role-0, got anthropic/claude-fake-large
- **D9.4-4 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.4-5 FAIL** (columns 3, 4, 5): sent gw-chat-de, got vendor/gw-chat; sent probe-role-0, got vendor/gw-chat
- **D9.4-5 FAIL** (columns 7, 9, 11): sent probe-role-0, got gw-chat-de
- **D9.4-5 FAIL** (columns 14): sent chat-openai-eu, got gpt-5-mini-2025-08-07; sent probe-role-0, got gpt-5-mini-2025-08-07
- **D9.4-5 FAIL** (columns 16): sent gw-claude-eu, got anthropic/claude-fake-large; sent probe-role-0, got anthropic/claude-fake-large
- **D9.4-5 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.5-1 N-A** (columns 1): needs --inspect (what the upstream received)
- **D9.5-1 N-A** (columns 6, 7, 8, 9, 10, 11): the inspected upstream did not receive the call for gw-chat-de
- **D9.5-1 FAIL** (columns 12, 13, 14, 15, 16, 17, 18): project=(absent), app=(absent), stage=(absent), developer=(absent)
- **D9.5-2 N-A** (columns 1): needs --inspect (what the upstream received)
- **D9.5-2 N-A** (columns 6, 7, 8, 9, 10, 11): the inspected upstream did not receive the call for gw-chat-de
- **D9.5-2 FAIL** (columns 12, 13, 14, 15, 16, 17, 18): ai-platform-costCenter=(absent)
- **D9.5-3 N-A** (columns 1): needs --inspect (what the upstream received)
- **D9.5-3 N-A** (columns 6, 7, 8, 9, 10, 11): the inspected upstream did not receive the call for gw-chat-de
- **D9.5-3 N-A** (columns 12, 13, 14, 15, 16, 17, 18): the platform sends no caller context to this upstream
- **D9.6-1 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.6-2 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.6-4 N-A** (columns 6, 7, 10, 12, 13, 14): no probed model speaks anthropic.messages
- **D9.6-5 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.7-1 FAIL** (columns 3, 16, 18): tokensPerMinute 1, 4 calls answered 200, 200, 200, 200: the limit never bit
- **D9.7-1 FAIL** (columns 4): 429 after 2 call(s), code 429: {"error":{"message":"Key cred_… is over its tokens per minute.","type":"rate_limit_error","code":"429"}}
- **D9.7-1 FAIL** (columns 5): 429 after 2 call(s), code 429: {"error":{"message":"Key cred_… is over its tokens per minute.","type":"rate_limit_error","code":"429"}}
- **D9.7-1 FAIL** (columns 7): 429 after 1 call(s), code 429: {"error":{"message":"Rate limit exceeded for api_key: 6021…. Limit type: tokens. …
- **D9.7-1 FAIL** (columns 9): 429 after 1 call(s), code 429: {"error":{"message":"Rate limit exceeded for api_key: a03f…. Limit type: tokens. …
- **D9.7-1 FAIL** (columns 11): 429 after 1 call(s), code 429: {"error":{"message":"Rate limit exceeded for api_key: 0dbe…. Limit type: tokens. …
- **D9.7-1 FAIL** (columns 14): 429 after 2 call(s), code rate_limit_exceeded: {"error":{"message":"Rate limit reached for gpt-5-mini in project proj_… organization org-fake0tangkraft on tokens per min (T…
- **D9.7-2 N-A** (columns 3, 16, 18): no 429 to read
- **D9.7-3 N-A** (columns 3, 16, 18): no 429 to read
- **D9.7-3 FAIL** (columns 4, 5, 7, 9, 11, 14): ai-platform-limit: (absent)
- **D9.8-1 N-A** (columns 17, 18): no probed model speaks an OpenAI protocol
- **D9.8-2 N-A** (columns 6, 7, 10, 12, 13, 14): no probed model speaks anthropic.messages
- **D9.8-6 N-A** (columns 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18): not provoked: needs a boundary the catalogue cannot serve, an approval policy, and a second stage
- **D9.8-7 N-A** (columns 1): the upstream accepted a chat request without messages
- **D9.8-7 N-A** (columns 17, 18): no probed model speaks openai.chat


Column 19 (live API Management in front of Foundry, 2026-12-13), reasons only:

- **D9.2-1 FAIL**: only `Authorization` was accepted; `x-api-key` and `api-key` answered 401 (one key header per API)
- **D9.3-4 FAIL**: `GET {anthropic}/v1/models` answered 404: `anthropic.messages` advertised but not deployed
- **D9.4-4, D9.4-5 FAIL** (SHOULD): the response and the stream carry the upstream's dated model name
- **D9.1-2, D9.6-4, D9.8-2 N-A**: no probed model speaks anthropic.messages
- **D9.1-3, D9.2-4, D9.5-1, D9.5-2, D9.5-3 N-A**: needs --inspect (what the upstream received)
- **D9.3-6 N-A**: fewer than two models to limit
- **D9.8-4 N-A**: needs a second user or --admin-token
- **D9.8-6 N-A**: not provoked: needs a boundary the catalogue cannot serve, an approval policy and a second stage
## Examples 10–13: live and emulated

The matrix above is the thin-platform harness against stand-ins. This section is the numbered examples 10 to 13
themselves, started with `aspire start` from `examples/dotnet/<nn>` and probed with the kit's probe
(`--admin-user anders.berg@tangkraft.test`, the model in brackets; `AIP_PROBE_SETTLE=10` live, `2` emulated). **Live** is the run against
the real service recorded in the example's README (2026-12-13/14). **Emulated** is `<Name>__Emulated=true` against
the kit's upstream emulators on 2026-12-14 from a source checkout before the release (kit branch `feat/ai-upstreams`,
99ffc33, since released as 0.4.0), no key and no network call outside the machine. **Emulated, 0.4.0** repeats it
the same day from the release: `AGENTICS_AI_KIT_SOURCE` unset, the packages from NuGet (0.4.0) and the platform and
upstream emulators from `ghcr.io/pksorensen/*-emulator:0.4.0` (seen in `docker ps`), in each example's default key mode
only (13 with `Vercel__EmulatorPaidPlan=true`). **Emulated, 0.5.0** is the same again from kit release 0.5.0 (the
request-member rules: `field_not_allowed`, attribution members removed), images at `:0.5.0`, the probe unchanged.
Cells are MUST pass / fail / n-a, then SHOULD pass / fail.

| Example | Mode | Live | Emulated | Emulated rows vs live | Emulated, 0.4.0 | Emulated, 0.5.0 |
| --- | --- | --- | --- | --- | --- | --- |
| 10-hetzner (`chat-eu`) | `shared` | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 | identical | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 |
| 10-hetzner | `pool` | not run from the example | 26 / 0 / 6; 5 / 0 | as `shared` live | not re-run | not re-run |
| 10-hetzner | `registration` | not run from the example | 26 / 0 / 6; 5 / 0 | as `shared` live | not re-run | not re-run |
| 11-anthropic (`chat-fast`) | `shared`, attribution on | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 | identical | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 |
| 11-anthropic | `pool` (live 1 key, emulated 2) | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 | identical | not re-run | not re-run |
| 12-openai (`chat-fast`) | `registration` | 20 / 0 / 12; 5 / 0 | 20 / 0 / 12; 5 / 0 | identical | 20 / 0 / 12; 5 / 0 | 20 / 0 / 12; 5 / 0 |
| 12-openai | `pool` | 20 / 0 / 12; 5 / 0 | 20 / 0 / 12; 5 / 0 | identical | not re-run | not re-run |
| 12-openai | `shared` | 20 / 0 / 12; 5 / 0 | 20 / 0 / 12; 5 / 0 | identical | not re-run | not re-run |
| 13-vercel (`chat-fast`) | `shared`, free-tier limit | 23 / 3 / 6; 4 / 1 | 23 / 3 / 6; 4 / 1 | identical, the same four rate-limit rows | not re-run | not re-run |
| 13-vercel | `shared`, emulator's paid plan | none (a free-tier account) | 26 / 0 / 6; 5 / 0 | D9.7-1, D9.7-3, D9.8-4, D9.8-5 pass | 26 / 0 / 6; 5 / 0 | 26 / 0 / 6; 5 / 0 |
| 13-vercel | `pool`, emulator's paid plan | not run (one key) | 26 / 0 / 6; 5 / 0 | as the line above | not re-run | not re-run |

The **Emulated, 0.4.0** cells are row by row the same as the source-checkout cells beside them (all 37 rows). So are the
**Emulated, 0.5.0** cells (all 37 rows, compared with the saved 0.4.0 output): neither the probe nor a smoke client
sends a member 0.5.0 rules, so none got `field_not_allowed`.

"Identical" is a row-by-row comparison of the emulated probe output with the saved output of the live run (all 37
rows). 10's `pool` and `registration` are compared with its live `shared` run, the only live run of 10. 12 has six more n-a rows than the others because its catalogue has no
model on Messages; the rest of the n-a rows in every example need `--inspect` or a second stage, which a real
provider cannot show. In the free-tier row of 13 the probe ran a minute after the smoke client, so the
smoke client did not use up the probe's budget.

Emulated, row by row:

| ID | Level | Requirement | 10 shared | 10 pool | 10 registration | 11 shared | 11 pool | 12 registration | 12 pool | 12 shared | 13 shared, free tier | 13 shared, paid plan | 13 pool, paid plan |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| D9.1-1 | MUST | §9.1 no data-plane path redirects | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.1-2 | MUST | §9.1 POST {anthropic}/v1/messages/count_tokens is served | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.1-3 | MUST | §9.1 anthropic-version and anthropic-beta reach the upstream unchanged | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.2-1 | MUST | §9.2 a key is accepted in every header of credentials.keyHeaders | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.2-2 | MUST | §9.2 with different values in two credential headers, Authorization is used | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.2-3 | MUST | §9.2 an unknown key is 401 invalid_credential | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.2-4 | MUST | §9.2 no credential header of the caller reaches the upstream | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.3-1 | MUST | §9.3 GET {openai}/models answers in the OpenAI list shape | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.3-2 | MUST | §9.3 it has one entry per granted role and per granted platform model | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.3-3 | MUST | §9.3 it has nothing beyond the grant | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.3-4 | MUST | §9.3 GET {anthropic}/v1/models answers in the Anthropic list shape | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.3-5 | MUST | §9.3 it is limited to models reachable over anthropic.messages | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.3-6 | MUST | §9.3 it honours the limit query parameter | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.4-1 | MUST | §9.4 a granted model role resolves | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.4-2 | MUST | §9.4 a granted platform model passes | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.4-3 | MUST | §9.4 anything else is 403 model_not_allowed | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.4-4 | SHOULD | §9.4 the response's model is the value the caller sent | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.4-5 | SHOULD | §9.4 the same in a streamed response | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.5-1 | MUST | §9.5 project, app, stage and developer are sent upstream | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.5-2 | MUST | §9.5 the registration's context keys are sent upstream | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.5-3 | MUST | §9.5 a reserved key the application supplied is overridden | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.6-1 | MUST | §9.6 a successful response carries the geography header | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.6-2 | MUST | §9.6 and {prefix}project, {prefix}app, {prefix}stage of the registration | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.6-3 | MUST | §9.6 so does GET models | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.6-4 | MUST | §9.6 so does a successful response on the Anthropic surface | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.6-5 | MUST | §9.6 so does a streamed response | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.7-1 | MUST | §9.7 a reached limit is 429 token_limit_exceeded | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | PASS | PASS |
| D9.7-2 | MUST | §9.7 with Retry-After in seconds | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.7-3 | SHOULD | §9.7 and {prefix}limit naming the limit | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | PASS | PASS |
| D9.8-1 | MUST | §9.8 an error on /openai is {error:{message,type,code}} with the protocol code | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.8-2 | MUST | §9.8 an error on /anthropic is {type:error,error:{type,message}} and message begins with the code | PASS | PASS | PASS | PASS | PASS | N-A | N-A | N-A | PASS | PASS | PASS |
| D9.8-3 | MUST | §9.8 model_not_allowed is 403 on both surfaces | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.8-4 | MUST | §9.8 a suspended registration is 403 registration_suspended (§8.10) | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | PASS | PASS |
| D9.8-5 | MUST | §9.8 a revoked key is 401 invalid_credential within 10 s (§8.8.3) | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | FAIL | PASS | PASS |
| D9.8-6 | MUST | §9.8 boundary_violation, registration_pending, stage_mismatch | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A | N-A |
| D9.8-7 | SHOULD | §9.8 an upstream 4xx is passed through in the surface's native shape | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |
| D9.8-8 | SHOULD | §9.8 no response header identifies the upstream | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS | PASS |

