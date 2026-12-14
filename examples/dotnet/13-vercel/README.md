# 13 · Vercel AI Gateway, with the platform holding the gateway keys

The platform in front of Vercel AI Gateway, as in [03](../03-vercel-ai-gateway), but with the gateway's own
provider in the platform instead of a plain OpenAI-compatible upstream. One switch, `Vercel:UpstreamKeys`, chooses
between one shared AI Gateway key and a pool of keys. Whatever the switch says, a consumer gets an `aip_` platform
key and nothing else (§9.2).

The kit verb is `ai.WithVercelAIGateway(key, (VercelOptions v) => …)` with `v.UpstreamKeys =
VercelUpstreamKeys.Shared | Pool(key2, …)`. Everything above and below the marked block in `Program.cs` is the same
as in the other examples. Tangkraft and its people are fictional; the models are real.

## A gateway as the upstream

In 10, 11 and 12 the platform talks to one model provider. Here it talks to a **gateway that itself talks to many
providers**: one AI Gateway key reaches hundreds of models from dozens of model makers, named `creator/model`
(`openai/gpt-5-mini`, `mistral/mistral-small`). The split of work is:

- **Vercel holds the provider relationships**: the accounts at the model makers, which provider serves a model,
  failover between them, and one bill in credits.
- **The platform stays the only issuer of per-person keys.** Developers and apps get `aip_` keys minted by the
  platform (§8.8), with the platform's grants, limits, metering and kill switch. They never hold a Vercel key, and
  the platform decides which Vercel key, if any, a request is sent with.

Three things follow from putting a router behind the platform, and the kit's provider handles each:

- **The caller must not steer the gateway.** Vercel takes routing instructions from the request body
  (`providerOptions.gateway`: fallback models, provider order, request-scoped keys; a top-level `models` fallback
  list; `provider`) and from headers: measured on 2026-12-13, an `ai-model-id` header wins over the body's `model`,
  and a fallback list made the gateway serve a model the caller was never granted. Since kit release 0.5.0 the platform
  refuses those body members with `400 field_not_allowed` (0.4.0 removed them and answered), removes `user` and
  `safety_identifier`, forwards only `anthropic-version`, `anthropic-beta` and `accept` of the
  caller's headers, and sets its own. A non-streamed answer whose routing names another model than the one asked
  for is refused with `502`. So the data plane is always `full`; `passthrough` is refused at start.
- **The answer must not say who served it.** Vercel's answers carry routing metadata (the serving provider, a
  `gen_…` generation id, also as the answer's `id`), billing in `usage` (`cost`, `market_cost`, `gateway_cost`,
  `is_byok`, …) and response headers (`Server: Vercel`, `X-Matched-Path`, `X-Generation-Id`, `x-vercel-id`, its own
  CORS). The platform removes the metadata and the billing members (token counts stay), replaces the `gen_` id with
  its own, relays only `Content-Type`, `Retry-After` and `Cache-Control`, echoes the platform's model name (§9.4),
  and redacts anything shaped like a `vck_` key. Prices are in the admin report only (§14.1).
- **Geography is what is enforced, not what is hoped for.** An unpinned gateway model can be served anywhere, so
  the kit publishes it as `global` and this example widens the platform's boundary with
  `WithDataBoundary("global")`. Without that line the platform's default EU boundary denies every registration with
  `boundary.unmeetable`. See "EU instead of global" below for the pinned alternative.

## Catalogue adoption

Vercel publishes its catalogue at `GET https://ai-gateway.vercel.sh/v1/models`, without a key: 534 models on
2026-12-13, each with type, context window, output limit, per-token prices, data-retention and training policy,
and (for 119 of them) the regions it can be served in. With a key and `?include_availability=true`, each model also
says whether this account may use it.

When the platform starts (`v.AdoptCatalog`, on by default) it checks every model in `Program.cs` against that
catalogue. The platform **does not start** when an id is not in the catalogue (`Vercel:UnknownModels=warn` starts
anyway, and requests for that model answer `502` until Vercel lists it), when a chat model is not a language model
or an embedding model not an embedding model, or when a pinned region or zero data retention is something the
model's providers do not offer. If the catalogue cannot be reached, the platform still starts. What it adopts
(limits, prices, availability) is shown in the admin report, never in discovery.

## Free tier and credits

The account behind this example is on the free (hobby) tier: `/v1/credits` showed a balance of USD 5 before it was
used. The tier is gated by model, not by surface. On this account on 2026-12-13, 271 of the 534 models were
eligible (`?include_availability`),
and 223 were refused as `plan_restricted`. Calls made directly at the gateway that day:

| Gateway model | Call | Answer |
| --- | --- | --- |
| `openai/gpt-5-mini` | Chat Completions (with `max_tokens`), Messages | `200`; about USD 0.0004 for a short reply, most of it reasoning |
| `mistral/mistral-small` | Chat Completions, Responses, Messages | `200`; about USD 0.00001 |
| `mistral/mistral-embed` | Embeddings | `200` |
| `openai/text-embedding-3-small` | Embeddings | `403` (free tier) |
| `anthropic/claude-haiku-5.5` | Messages | `403` "Free tier users do not have access to this model" |

That is why the catalogue here is `chat-fast` → `openai/gpt-5-mini` (also the `chat` default), `chat-open` →
`mistral/mistral-small` (an open-weights model) and `embed` → `mistral/mistral-embed`, rather than the
`text-embedding-3-small` and Haiku a paid account would take. Every chat model is offered on Chat Completions,
Responses and Messages; the embedding model on Embeddings.

The free tier also allows **5 requests a minute per model**; over that, Vercel answers `429` with `Retry-After`,
and the caller gets the platform's `429` with the same `Retry-After`. A smoke run is expected to stay under it (one
call on `chat-open`, three on `gpt-5-mini` through `chat` and `chat-fast`); the conformance probe is not, so
expect `429` rows unless you wait between runs or buy credits.

How the platform maps the gateway's answers:

| Vercel says | The caller gets |
| --- | --- |
| `403 no_providers_available` (a model outside the plan) | `502`: the platform does not serve this model. Never `invalid_credential`; the caller's key was fine. Sent once, not retried. |
| `401` (a revoked or wrong Vercel key) | `502`, never `invalid_credential`. In a pool, the key is skipped for a while and the next key serves. |
| `402` (credits spent, or a key's budget reached) | `503` (`api_error`) with `Retry-After` (`budgetRetrySeconds`, 5 minutes), and no `token_limit_exceeded`: it is the account's credit, not a registration's limit (§9.7). In a pool, the next key serves. |
| `429 rate_limit_exceeded` | the platform's `429` with Vercel's `Retry-After`, without the `x-ratelimit-*` headers |
| `404 model_not_found` | `502` |
| any other error | relayed, with anything key-shaped redacted, the gateway id replaced by the platform's model name, and the serving provider's name replaced where the same answer names it in its routing block |

The `403`, `401`, `404` and `429` rows are what the kit's live test and direct calls saw on 2026-12-13. The `402`
rows and pool failover were only seen on the kit's stand-in gateway: a free-tier account cannot produce them.

## The key modes

| `Vercel:UpstreamKeys` | At Vercel | Secrets | Use it when |
| --- | --- | --- | --- |
| `shared` (default) | Your one AI Gateway key for every request. | `vercel-key` | You try it out, or the platform's own limits are enough. |
| `pool` | `PoolSize` keys you made at Vercel (for example one per budget), requests spread over them round-robin. A key Vercel refuses (`401`) or whose budget is spent (`402`) is skipped for a while. | `vercel-key`, `vercel-key-2`, … | More rate limit, separate budgets, or a key you want to retire without a failing request. Rotation is yours: make a new key at Vercel, change the parameter, restart. |
| `registration` | Not offered: the example stops with the reason. | | |

**Why there is no key per registration.** Vercel can create, list, delete and set a quota on AI Gateway keys
(`api.vercel.com/v1/api-keys`), but only with a **Vercel account access token**. An AI Gateway key cannot call
those endpoints, and this example has no access token. The platform's separation per registration is therefore its
own: grants, limits and metering per `aip_` key, and optionally `Vercel:Attribution`.

In every mode:

- **A Vercel key never leaves the platform.** It is not in a credential, in discovery, in an error body, in an
  answer, in a response header or in a log line. Whether a platform may ever hand out an upstream key is an open
  question for Draft 3 and is not implemented.
- **Attribution names a registration, never a person.** With `Vercel:Attribution=true` the platform sends
  `ai-reporting-user: <project>/<app>/<stage>`, so Vercel's spend report can be grouped by registration. It is off
  by default, because Vercel bills each reporting write (about USD 0.075 per 1,000), and the spend report itself
  (`/v1/report`) needs a paid plan.

The settings, in `appsettings.json` or the environment (`Vercel__UpstreamKeys=pool`):

| Setting | Default | Meaning |
| --- | --- | --- |
| `Vercel:Emulated` | `false` | `true`: the kit's AI Gateway emulator instead of Vercel; no secret is asked for |
| `Vercel:EmulatorPaidPlan` | `false` | emulated only: lift the emulator's free-tier limit of 5 requests a minute per model |
| `Vercel:UpstreamKeys` | `shared` | `shared` or `pool` |
| `Vercel:PoolSize` | `2` | pool mode: keys in the pool, `vercel-key` plus `vercel-key-2` … `vercel-key-N`; at least 2 |
| `Vercel:Attribution` | `false` | send the registration id as `ai-reporting-user` |
| `Vercel:UnknownModels` | `error` | `warn`: start even when a model id is not in Vercel's catalogue |
| `Example:PlatformPort` | `7773` | where the platform listens |
| `Example:VercelPort` | `7775` | emulated only: where the AI Gateway emulator listens |

## EU instead of global

Vercel can pin inference to a region (`v.InferenceRegion = "eu"`, also `us`, `au`, `jp`). The pin is per upstream
and goes on every request, and the models are then published as `EU`. It only works with models whose catalogue
entry lists that region: none of this example's three does (`openai/gpt-5-mini` and the Mistral models list no
regions), so pinning them stops the platform at start. Free-tier models that list `eu` on 2026-12-13 include
`openai/gpt-4o-mini`, `amazon/nova-micro` and `amazon/nova-lite`, and `openai/gpt-4o-mini` and `amazon/nova-micro`
answered `200` with an EU pin when called directly. An EU variant of the block, without `WithDataBoundary("global")`:

```csharp
ai.WithVercelAIGateway(vercelKey, (VercelOptions v) =>
{
    v.InferenceRegion = "eu";
    v.Models(m => m.Add("chat-eu", "openai/gpt-4o-mini").Default("chat", "chat-eu"));
});
```

This variant has not been run through the platform; the kit's tests cover a pinned model being granted under an EU
boundary on its stand-in gateway.

## Run without keys

`Vercel:Emulated=true` puts the kit's AI Gateway emulator behind the platform instead of Vercel: no account, no
secret, no credit. The emulator brings its default key and one seeded key per pool member, so no parameter asks for
a secret, and its catalogue has this example's three models, so the check at start passes. Like a free-tier
account it allows 5 requests a minute per model; `Vercel:EmulatorPaidPlan=true` lifts that, which the conformance
probe needs to pass every row.

```sh
cd examples/dotnet/13-vercel
Vercel__Emulated=true aspire start              # shared mode, free tier; the platform on 7773, the emulator on 7775
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7773
aspire stop
```

`Vercel__Emulated=true Vercel__EmulatorPaidPlan=true Vercel__UpstreamKeys=pool aspire start` tries the pool without
the rate limit.

The emulator and its hosting package (`Agentics.Extensions.Aspire.VercelAIGateway`) are in kit release 0.4.0 and later;
`../Directory.Build.props` uses 0.5.0 by default: a plain `aspire start` takes the packages from NuGet and runs the
platform and the emulator from their published images (`ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/vercel-ai-gateway-emulator:0.5.0`). To build against a source checkout of the kit instead, set
`AGENTICS_AI_KIT_SOURCE` to it before `aspire start`; the emulators then run from that source too.
The conformance probe is not in a package: it runs from a kit checkout
(`<kit checkout>/tests/AIPlatform.ConformanceProbe`). Setting `AGENTICS_AI_KIT_SOURCE` to that checkout only for
the probe would also switch the example's build to it, so give the probe the path directly.

## Running against Vercel

The options overload `WithVercelAIGateway(key, (VercelOptions v) => …)` is in kit release 0.4.0, so this builds from NuGet like the run without
keys. The live run under "What was run" was from a source checkout of the kit (branch `feat/vercel`), before the release.

```sh
cd examples/dotnet/13-vercel
dotnet user-secrets set Parameters:vercel-key '<AI Gateway key>'
dotnet user-secrets set Parameters:vercel-key-2 '<a second AI Gateway key>'   # pool mode only
aspire start                                    # shared mode; the platform on http://localhost:7773
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7773
aspire stop
```

Pool mode: `Vercel__UpstreamKeys=pool aspire start`, or change `appsettings.json`.

Ports: the platform on 7773 (`Example__PlatformPort` moves it), the dashboard on 7774, OTLP on 7772 and the
resource service on 7779. Every port from 7770 to 7779 is used by some example, so 13 overlaps 09, 10, 11 and 12
and runs on its own. The dashboard, OTLP and resource-service ports are in `Properties/launchSettings.json`; edit them
there to move them.

The smoke client chats with `chat`, `chat-fast` and `chat-open` and sends one Messages call on `chat`, and leaves
`embed` out. `gpt-5-mini` reasons before it answers; the client asks for up to 1024 output tokens and reads the first
`text` block on Messages, and the gateway accepts `max_tokens` for it on Chat Completions (measured directly). To
try embeddings by hand, mint a developer key as in §8.8 (or with `pks ai`) and:

```sh
curl -s http://localhost:7773/openai/v1/embeddings -H "Authorization: Bearer $AIP_KEY" \
  -H 'content-type: application/json' -d '{"model":"embed","input":"Tangkraft"}'
```

The conformance probe, with the free tier's rate limit in mind (see above):

```sh
AIP_PROBE_SETTLE=10 dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- \
  http://localhost:7773 --admin-user anders.berg@tangkraft.test --models chat-open
```

`GET /api/v1/admin/upstreams/vercel/native-usage` (admin) shows the account's credits (`/v1/credits`: balance and
total used), the adopted catalogue entries with their prices, and the state of each pool key, by position, never
by key.

## Cost

- The gateway bills in credits at its per-token prices, which it reports per call (`usage.cost`, removed before the
  answer reaches an app; the admin report shows the credit balance). A smoke run is a
  handful of short calls and costs well under one US cent; most of it is `gpt-5-mini`'s reasoning.
- On the free tier the exposure is the USD 5 of credits, and the gateway answers `402` when
  they are spent (the caller gets `503`). On a paid account, set a budget per key at Vercel; budgets are applied with a delay.
- Stopping the AppHost leaves nothing behind at Vercel: the platform creates no keys there in any mode.

## What was run

On 2026-12-13, calls made directly at the gateway with this example's key, not through the platform: the calls
in the table under "Free tier and credits", `gpt-4o-mini` and `nova-micro` with an EU pin, and `/v1/credits`.

From this example, on 2026-12-13/14, started with `aspire start` against the kit's `feat/vercel` branch, in `shared`
mode: the conformance probe (`--models chat-fast`) gave MUST 23 pass, 3 fail, 6 n/a and SHOULD 4 pass, 1 fail. All
four failing rows (D9.7-1, D9.7-3, D9.8-4, D9.8-5) were the free tier's 5 requests a minute per model hitting the
probe's "before" calls. Each passed when run by hand with 15 seconds between calls. With pacing, nine calls
covering every surface, streamed and not, all answered `200`. One call carried `ai-model-id` naming a paid-only
model, and one carried a top-level `models`, `provider` and `safety_identifier` (answered then, with the members
removed; since kit release 0.5.0 such a call is `400 field_not_allowed`). No answer carried a gateway header,
a billing member or a `gen_` id. `pool` mode and the `402` path were not run, because there is one key and the
credit is not spent.

The kit's own live test (`tests/AIPlatform.Emulator.Tests/VercelLiveTests.cs`) ran the platform's Vercel provider
against the real gateway on a free-tier account the same day: chat, streamed chat, a streamed Responses call and a
Messages call answering `200`, a plan-restricted model as `502`, the admin report with the real credits, and no key
or `x-vercel-id` in any answer.

### Emulated

On 2026-12-14, emulated (`Vercel__Emulated=true`) from a source checkout of the kit before its release (branch `feat/ai-upstreams`, since released as 0.4.0), one setting at a
time:

| Mode | .NET smoke client | Conformance probe, `--models chat-fast` | At the emulator |
| --- | --- | --- | --- |
| `shared`, free-tier limit on | 10 of 10 | MUST 23 pass, 3 fail, 6 n-a; SHOULD 4 pass, 1 fail (a minute's pause after the smoke client) | one key |
| `shared`, `EmulatorPaidPlan=true` | 10 of 10 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | one key |
| `pool`, `EmulatorPaidPlan=true` | 10 of 10 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | both keys used (7 and 8 requests) |

With the limit on, the failing rows are the same four as in the live run above (D9.7-1, D9.7-3, D9.8-4, D9.8-5),
with the same cause, and every other row matches it. With the limit off those four pass. The process listening
on 7775 was the AI Gateway emulator in each run.

From the release, on 2026-12-14: `Vercel__Emulated=true Vercel__EmulatorPaidPlan=true aspire start` with `AGENTICS_AI_KIT_SOURCE` unset, so the
kit came from NuGet (`Agentics.Extensions.Aspire.*` 0.4.0) and the emulators from their published images
(`ghcr.io/pksorensen/ai-platform-emulator:0.4.0` and `ghcr.io/pksorensen/vercel-ai-gateway-emulator:0.4.0`, checked with `docker ps`), in
`shared`, `EmulatorPaidPlan=true` mode only: .NET smoke client 10 of 10; conformance probe (`--models chat-fast`, `AIP_PROBE_SETTLE=2`) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row
the same as the source-checkout run of that mode. The platform read the catalogue at start from the emulator, not from Vercel.

From kit release 0.5.0, on 2026-12-14, the same way (`Vercel__Emulated=true Vercel__EmulatorPaidPlan=true aspire start`, `AGENTICS_AI_KIT_SOURCE` unset,
`Agentics.Extensions.Aspire.*` 0.5.0 from NuGet, `ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/vercel-ai-gateway-emulator:0.5.0` in `docker ps`), `shared`, `EmulatorPaidPlan=true` mode only: .NET smoke client 10 of 10; conformance probe
(`--models chat-fast`, `AIP_PROBE_SETTLE=2`, the probe unchanged since the 0.4.0 run) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row the same as the 0.4.0
run. Neither got a `field_not_allowed`: they send none of the members 0.5.0 rules. With a key of its own, Chat Completions answered `200` with `user` and `safety_identifier` (not refused; 0.5.0 removes them, which was not checked at the emulator) and `400 field_not_allowed` (`error.param` `service_tier`, `store`) with `service_tier: "priority"` or `store: true`. A top-level `models` or `provider`, or `providerOptions.gateway`, is now `400 field_not_allowed` naming the member (0.4.0 removed them and answered `200`); on Messages `metadata.user_id` and `user_profile_id` answered `200` and `speed: "fast"` got `400` (`field_not_allowed: speed:`).
