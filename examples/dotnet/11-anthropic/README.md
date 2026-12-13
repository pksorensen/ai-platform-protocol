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
own, not profiles of an earlier `.local/`.

### The admin key

`Anthropic:AdminKey=true` asks for `anthropic-admin-key` (`sk-ant-admin…`). The platform uses it server-side only:
usage and cost reports filtered to its own keys and profiles, the organisation's rate limits, and the status of
pool keys. It never changes a key except a pool member an admin suspends or resumes. It is not needed for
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
| `Anthropic:UpstreamKeys` | `shared` | `shared` or `pool` |
| `Anthropic:PoolSize` | `1` | pool only: how many further keys, read from `anthropic-key-1` … `anthropic-key-N` |
| `Anthropic:Attribution` | `true` | a user profile per registration |
| `Anthropic:AdminKey` | `false` | also ask for `anthropic-admin-key`, for usage, cost, rate limits and pool key status |

A secret is asked for only by the setting that uses it.

## Running

The options overload `WithAnthropic(key, a => …)` is not in a kit release yet: build against a source checkout of
the kit that has it (branch `feat/anthropic`).

```sh
export AGENTICS_AI_KIT_SOURCE=<path to a checkout of the kit>
cd examples/dotnet/11-anthropic
dotnet user-secrets set Parameters:anthropic-key '<API key from the Console, developer role or higher>'
dotnet user-secrets set Parameters:anthropic-admin-key '<admin key>'     # only with Anthropic:AdminKey=true
aspire start                                    # shared mode, attribution on; the platform on http://localhost:7771
AIP_MODELS=chat-fast dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7771
aspire stop
```

`AIP_MODELS` (a comma list) makes the smoke client call only those roles; the grant still asks for every model.
Without it the client calls every granted model on the OpenAI path and the first one, alphabetically, on Messages
(here `chat`, Sonnet). The TypeScript and Go clients read the same variable.

Ports: the platform on 7771, the dashboard on 7772, OTLP on 7773 and the resource service on 7770.

The conformance probe from the kit, against the cheapest model:

```sh
dotnet run --project $AGENTICS_AI_KIT_SOURCE/tests/AIPlatform.ConformanceProbe -- \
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

On 2026-12-13, in `shared` mode with **attribution off** (`Anthropic__Attribution=false`), against the real
Anthropic API, with `aspire start` and `aspire stop` from the Aspire 17 CLI and no admin key:

- Discovery answered `ai-platform/1` with the OpenAI and Anthropic surfaces; the catalogue listed `chat-fast`,
  `chat` and `chat-large`, all `global`.
- The first smoke run was denied its grant: the platform's data boundary was `EU` and the models are `global`.
  `Program.cs` now widens the boundary with `ai.WithDataBoundary("global")`, as 03 does.
- `AIP_MODELS=chat-fast` with the .NET smoke client: **8 of 8 passed**: OpenAI chat on `chat-fast` (through the
  compatibility endpoint) and Messages on `chat-fast`, both with the §9.6 headers (`ai-platform-geography: global`).
- The organisation had no user profiles before the run and none after it.

Attribution was off because the profile's reference is fixed by the kit (`aipreg_…`) and the run was made in an
organisation with other applications in it. The kit's own live tests ran attribution on and required (one profile
per registration, then deleted) and the pool (suspend and resume of one key). `pool`, attribution and the
conformance probe were not run from this example; the TypeScript and Go clients were type-checked, not run.
