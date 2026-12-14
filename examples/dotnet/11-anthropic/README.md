# 11 · Anthropic, with the platform holding the keys

The platform in front of the Anthropic API (`https://api.anthropic.com`), with the question [10](../10-hetzner)
asks of Hetzner: **how does the platform hold its keys upstream?** At Anthropic the answer is shaped by what the
API cannot do: it cannot create keys. Two switches choose between one shared key and a pool of keys you made
yourself, and whether every registration gets an Anthropic *user profile* of its own. Whatever the switches say,
a consumer gets an `aip_` platform key and nothing else (§9.2).

The kit verb is `ai.WithAnthropic(key, a => …)` with `a.UpstreamKeys = AnthropicUpstreamKeys.Shared | Pool(keys)`,
`a.Attribution` and an optional `a.AdminKey`. Everything above and below the marked block in `Program.cs` is the
same as in the other examples. Tangkraft and its people are fictional; the models are real.

## What Anthropic offers, next to Hetzner

| | Hetzner (example 10) | Anthropic (this example) |
| --- | --- | --- |
| Surfaces | OpenAI (chat, responses, embeddings) and Messages | Messages natively; `/v1/chat/completions` through Anthropic's OpenAI SDK compatibility endpoint (no `/v1/responses`, no embeddings) |
| Where it runs | EU, Hetzner's own data centres | the kit declares the models `global` by default (`a.Geography`); an operator whose workspace has data residency can declare a narrower geography |
| Can the platform make keys? | yes: a Hetzner API token mints inference tokens with a cost cap | **no**: keys are made in the Console only. The Admin API can rename a key and set it active or inactive, nothing more |
| Key modes in the kit | `shared`, `pool` (minted), `registration` (one token each) | `shared`, `pool` (keys you made in the Console). No key per registration |
| Per-registration separation upstream | its own token and cost cap | a **user profile** per registration (attribution), not a key |
| Limits | per token: a monthly cost cap, 100 requests a minute per model | the organisation's (rate limits per model group, spend limits); a 429 is never retried on another key of the same organisation |
| Usage and cost | per token, through the API token | through the **Admin API** (`sk-ant-admin…`): usage and cost analytics grouped by key, workspace, user profile or inference geography; cost in **cents of USD** as decimal strings, up to about **4 hours behind** |

### The two key modes

| `Anthropic:UpstreamKeys` | At Anthropic | Secrets | Use it when |
| --- | --- | --- | --- |
| `shared` (default) | Your one key for every request. | `anthropic-key` | You try it out, or the organisation's own limits are enough. |
| `pool` | Your key plus `PoolSize` further keys you made in the Console, requests spread over them. A key the API refuses is skipped. With the admin key, the platform also reads each key's status and expiry (it matches them by the key's hint, it never sends a key anywhere), warns before one expires, and lets an admin take a key out of rotation and back (`POST /api/v1/admin/upstreams/anthropic/keys/{member}/suspend` and `/resume`). | `anthropic-key`, `anthropic-key-1` … `anthropic-key-N` | Rotating a leaked key away with no request failing, or keys that expire on different days. Not for more throughput: rate limits belong to the organisation, not to the key. |

There is no `registration` mode. A key per registration would need a key made by hand in the Console per
registration (or per workspace), or **workload identity federation**: Anthropic exchanging a token from the
platform's own OIDC issuer for a short-lived credential scoped to a workspace. That is the keyless path for spec
Draft 3 and is not implemented here.

### Attribution: a user profile per registration

With `Anthropic:Attribution=true` (the default) the platform makes one Anthropic user profile per registration
(`POST /v1/user_profiles`, with the inference key, which needs the developer role or higher; the admin key cannot
do it) and sends its id as `anthropic-user-profile-id` on every request of that registration. A safety action by
Anthropic then lands on one registration instead of the whole organisation. The profile carries an opaque
reference derived from the registration, never a person's name or email. A caller's own
`anthropic-user-profile-id` header is dropped either way, so it cannot be spoofed. Off: no profile is made.

The platform reuses a registration's profile after a restart as long as `.local/` survives (the reference is
derived from a secret kept there). With a fresh `.local/` it makes new profiles; it removes duplicates of its
own, not profiles of an earlier `.local/` or of a revoked registration: those stay in the organisation until
someone deletes them.

The platform replaces a registration's profile only when Anthropic refuses the exact id it sent, and never one
Anthropic has restricted. A caller's own body field of a similar name (`user_profile_id`) is removed before the request leaves, on both
data planes (kit release 0.5.0; earlier it was refused), as are `metadata.user_id` and, on the OpenAI path, `user`
and `safety_identifier`.

### The admin key

`Anthropic:AdminKey=true` asks for `anthropic-admin-key` (`sk-ant-admin…`). The platform uses it server-side only:
usage and cost per key the platform holds (key-wide: a key also used by another app counts that traffic too) and
per user profile it made (only the platform's requests), the organisation's rate limits, and the status of pool
keys. Its one write is a pool member an admin suspends or resumes, which sets that key inactive or active in the
organisation; in `shared` mode suspend and resume are refused (409). It is not needed for
`shared`, and it cannot serve requests or make profiles. In the organisation this example was run in, spend
limits could not be read or set through it (`organization_type_not_supported`).

In every mode:

- **Per-person keys come from the platform.** A developer or an app gets an `aip_` key minted by the platform
  (§8.8). The platform decides which Anthropic key a request is sent with.
- **An Anthropic key never leaves the platform.** Not in a credential, in discovery, in an error body (anything
  shaped like `sk-ant-…` is scrubbed), in a response header or in a log line. A key in a consumer's hands would go
  around the platform's grants, limits and metering. Whether a platform may ever hand out an upstream key is an
  open question for Draft 3 and is not implemented.
- **Anthropic's own identifiers stay behind.** `request-id`, the organisation and workspace id headers and the
  organisation's `anthropic-ratelimit-*` numbers (and `x-request-id` and `x-ratelimit-*` from the compatibility
  endpoint) are not relayed: they describe the whole organisation, not the caller.

How the platform maps Anthropic's answers:

| Anthropic says | The caller gets |
| --- | --- |
| `429` rate limit | a `429` with Anthropic's `Retry-After`, not retried on another key |
| a spend cap or spend limit reached | `429 token_limit_exceeded` |
| `401` / `403` for the platform's own key | `502`, never `invalid_credential`: the caller's key was fine |
| `404` for a model id (a catalogue entry Anthropic does not serve) | `502` |
| `529` overloaded | relayed |
| a model the platform does not grant | `403` before Anthropic is asked |

## The models

| Platform model | Anthropic model | Surfaces |
| --- | --- | --- |
| `chat-fast` | `claude-haiku-5-5` | Messages, and Chat Completions through the compatibility endpoint |
| `chat` | `claude-sonnet-5-5` | Messages |
| `chat-large` | `claude-opus-5-5` | Messages |

Chat Completions is offered on `chat-fast` only, to show that it works. Anthropic does not recommend the
compatibility endpoint for production (`n` must be 1; prompt caching and some fields are not supported).

## Settings

In `appsettings.json` or the environment (`Anthropic__UpstreamKeys=pool`):

| Setting | Default | Meaning |
| --- | --- | --- |
| `Anthropic:Emulated` | `false` | `true`: the kit's Anthropic emulator instead of Anthropic; no secret is asked for |
| `Anthropic:UpstreamKeys` | `shared` | `shared` or `pool` |
| `Anthropic:PoolSize` | `1` | pool only: how many further keys, read from `anthropic-key-1` … `anthropic-key-N` |
| `Anthropic:Attribution` | `true` | a user profile per registration |
| `Anthropic:AdminKey` | `false` | also ask for `anthropic-admin-key`, for usage, cost, rate limits and pool key status |
| `Anthropic:ReferencePrefix` | `aipreg_` | the start of each user profile's `reference_id` (the rest is an opaque hash) |
| `Anthropic:Instance` | derived | the `aip-platform` metadata value that marks this platform's user profiles |
| `Example:AnthropicPort` | `7774` | emulated only: where the Anthropic emulator listens |

A secret is asked for only by the setting that uses it.

## Run without keys

`Anthropic:Emulated=true` puts the kit's Anthropic emulator behind the platform instead of the Anthropic API: no
account, no secret, nothing to pay. The emulator brings an API key, an admin key and one seeded key per pool member,
so no parameter asks for a secret. Both switches work as against Anthropic: `pool` spreads requests over the
emulator's key and `PoolSize` seeded ones, and attribution makes one user profile per registration at the emulator.

```sh
cd examples/dotnet/11-anthropic
Anthropic__Emulated=true aspire start           # shared mode, attribution on; the platform on 7771, the emulator on 7774
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7771
aspire stop
```

`Anthropic__Emulated=true Anthropic__UpstreamKeys=pool Anthropic__PoolSize=2 aspire start` tries the pool. Calls
cost nothing here, so `AIP_MODELS` is not needed.

The emulator and its hosting package (`Agentics.Extensions.Aspire.Anthropic`) are in kit release 0.4.0 and later;
`../Directory.Build.props` uses 0.5.0 by default: a plain `aspire start` takes the packages from NuGet and runs the
platform and the emulator from their published images (`ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/anthropic-emulator:0.5.0`). To build against a source checkout of the kit instead, set
`AGENTICS_AI_KIT_SOURCE` to it before `aspire start`; the emulators then run from that source too.
The conformance probe is not in a package: it runs from a kit checkout
(`<kit checkout>/tests/AIPlatform.ConformanceProbe`). Setting `AGENTICS_AI_KIT_SOURCE` to that checkout only for
the probe would also switch the example's build to it, so give the probe the path directly.

## Running against Anthropic

The options overload `WithAnthropic(key, a => …)` is in kit release 0.4.0, so this builds from NuGet like the run without
keys. The live run under "What was run" was from a source checkout of the kit (branch `feat/anthropic`), before the release.

```sh
cd examples/dotnet/11-anthropic
dotnet user-secrets set Parameters:anthropic-key '<API key from the Console, developer role or higher>'
dotnet user-secrets set Parameters:anthropic-admin-key '<admin key>'     # only with Anthropic:AdminKey=true
aspire start                                    # shared mode, attribution on; the platform on http://localhost:7771
AIP_MODELS=chat-fast dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7771
aspire stop
```

`AIP_MODELS` (a comma list) makes the smoke client call only those roles; the grant still asks for every model.
Without it the client calls every granted model on the OpenAI path and the first one by role name (ordinal sort),
on Messages (here `chat`, Sonnet). The .NET, TypeScript and Go clients sort the same way and read the same variable.

Ports: the platform on 7771, the dashboard on 7772, OTLP on 7773 and the resource service on 7770.

The conformance probe from the kit, against the cheapest model:

```sh
dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- \
  http://localhost:7771 --admin-user anders.berg@tangkraft.test --models chat-fast
```

`--admin-user` is the emulator's demo admin, for the kill-switch row. The probe registers three apps, so with
attribution on it makes three user profiles.

### Cost

Every call is billed to the organisation that owns `anthropic-key`, at Anthropic's list price for the model. The
smoke client with `AIP_MODELS=chat-fast` makes two short Haiku calls; without it, one Haiku call on the OpenAI path
and one Messages call on `chat` (Sonnet). Opus is called by neither. The probe makes many calls and several registrations, so run it with `--models chat-fast`. With
attribution on, every registration leaves a user profile in the organisation: delete them afterwards if the
organisation is not a throwaway one (`GET /v1/user_profiles`, then `DELETE /v1/user_profiles/{id}`, with the
inference key). The admin key shows what was spent, in cents, but only up to about 4 hours later.

## What was run

On 2026-12-13, against the real Anthropic API, with `aspire start` and `aspire stop` from the Aspire 17 CLI, no admin
key, and the kit's conformance probe (`AIP_PROBE_SETTLE=10 … --admin-user anders.berg@tangkraft.test --models chat-fast`):

| Mode | Settings | MUST | SHOULD |
| --- | --- | --- | --- |
| shared, attribution on | `Anthropic__ReferencePrefix=aipp-test- Anthropic__Instance=aipp-test-live` | 26 pass, 0 fail, 6 n-a | 5 pass |
| shared, attribution off | `Anthropic__Attribution=false` | 26 pass, 0 fail, 6 n-a | 5 pass |
| pool of one key | `Anthropic__UpstreamKeys=pool`, `anthropic-key-1` = the same key, attribution on | 26 pass, 0 fail, 6 n-a | 5 pass |

- The six n-a rows need `--inspect` (what the upstream received) or an approval policy and a second stage; a real
  Anthropic cannot show what it received. The kit's offline tests cover them against a fake.
- The first probe run failed D9.1-2: the probe sent `max_tokens` and `stream` to `count_tokens`, which Anthropic
  refuses with 400 (the platform relayed that correctly). Fixed in the probe.
- With attribution on, the smoke client and the probe's three registrations made one user profile each
  (`reference_id` `aipp-test-…`); a second probe run reused them. With attribution off none were made.
- In the pool, the same key given twice counts once: the platform's pool view shows one member, `key-1`, in
  rotation. Spreading over several keys, skipping a deactivated key and rotation were not testable with one key.
- `chat` (Sonnet) and `chat-large` (Opus) were each called once on Messages: both answered with the role as `model`.
- The smoke client passed 8 of 8 with `AIP_MODELS=chat-fast`.
- Re-run later the same day after the review fixes (shared, attribution on): probe 26 pass, 0 fail, 6 n-a, 5 SHOULD;
  the .NET, TypeScript and Go smoke clients 8 of 8 each. A body field `user_profile_id` from a caller got
  Anthropic's own 400 and did not replace the platform's profile (since kit release 0.5.0 the platform removes it
  before the request leaves).
- No `sk-ant-` string and no part of the key appeared in the probe output or in the emulator's logs. The profiles were
  deleted afterwards.

### Emulated

On 2026-12-14, emulated (`Anthropic__Emulated=true`) from a source checkout of the kit before its release (branch `feat/ai-upstreams`, since released as 0.4.0), attribution on,
one mode at a time:

| Mode | .NET smoke client | Conformance probe, `--models chat-fast` | At the emulator |
| --- | --- | --- | --- |
| `shared` | 8 of 8 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | 4 user profiles (the smoke client's registration and the probe's three), one key |
| `pool`, `PoolSize=2` | 8 of 8 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | 4 user profiles; requests spread over 3 keys (the emulator's own and 2 pool keys) |

Every probe row has the same result as the live runs above. The process listening on 7774 was the Anthropic
emulator in each run.

Re-run the same day, shared mode, after two kit fixes: the emulator's OpenAI compatibility endpoint now sends the
six `x-ratelimit-*` headers the live one sends (the platform strips them; probe row D9.8-8 still passes), and a
caller's body field `user_profile_id` is now the platform's own 400 before it reaches Anthropic, with attribution
on or off and on either data plane (since kit release 0.5.0 it is removed instead, on both planes). Anthropic's own 400 in the live run above is what a malformed value
gets; a valid profile id of the organisation would have been accepted and used when no header was present. Result: .NET smoke client 8 of 8;
probe MUST 26 pass, 0 fail, 6 n-a, SHOULD 5 pass; no `sk-ant-` string in either output.

From the release, on 2026-12-14: `Anthropic__Emulated=true aspire start` with `AGENTICS_AI_KIT_SOURCE` unset, so the
kit came from NuGet (`Agentics.Extensions.Aspire.*` 0.4.0) and the emulators from their published images
(`ghcr.io/pksorensen/ai-platform-emulator:0.4.0` and `ghcr.io/pksorensen/anthropic-emulator:0.4.0`, checked with `docker ps`), in
`shared`, attribution on mode only: .NET smoke client 8 of 8; conformance probe (`--models chat-fast`, `AIP_PROBE_SETTLE=2`) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row
the same as the source-checkout run of that mode. At the emulator: 4 user profiles and one key, as above; no `sk-ant-` string in either output.

From kit release 0.5.0, on 2026-12-14, the same way (`Anthropic__Emulated=true aspire start`, `AGENTICS_AI_KIT_SOURCE` unset,
`Agentics.Extensions.Aspire.*` 0.5.0 from NuGet, `ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/anthropic-emulator:0.5.0` in `docker ps`), `shared`, attribution on mode only: .NET smoke client 8 of 8; conformance probe
(`--models chat-fast`, `AIP_PROBE_SETTLE=2`, the probe unchanged since the 0.4.0 run) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row the same as the 0.4.0
run. Neither got a `field_not_allowed`: they send none of the members 0.5.0 rules. With a key of its own, Chat Completions answered `200` with `user` and `safety_identifier` (not refused; 0.5.0 removes them, which was not checked at the emulator) and `400` naming the member with `service_tier: "priority"` or `store: true`. On Messages, `metadata.user_id` with a body `user_profile_id` answered `200` (not refused), and `speed: "fast"` got `400` with a message beginning `field_not_allowed: speed:`.
