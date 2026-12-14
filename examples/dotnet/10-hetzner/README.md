# 10 · Hetzner, with the platform holding the keys

The platform in front of Hetzner's Inference API, as in [06](../06-hetzner), but with the question 06 leaves out:
**how does the platform hold its keys at Hetzner?** One switch, `Hetzner:UpstreamKeys`, chooses between one
shared token, a pool of tokens the platform mints and rotates, and one token per registration. Whatever the
switch says, a consumer gets an `aip_` platform key and nothing else (§9.2).

The kit verb is `ai.WithHetzner(key, h => …)` with `h.UpstreamKeys = HetznerUpstreamKeys.Shared | Pool(n) |
PerRegistration(...)`. Everything above and below the marked block in `Program.cs` is the same as in the other
examples. Tangkraft and its people are fictional; the models are real.

## What Hetzner offers

One Inference API at `https://inference.hetzner.com/v1`, in Hetzner's own data centres in the EU, with zero data
retention. It speaks both surfaces the platform serves:

- OpenAI: `GET /models`, `POST /chat/completions`, `/responses`, `/embeddings`;
- Anthropic: `POST /v1/messages` and `/v1/messages/count_tokens`, with `Authorization: Bearer` only (no `x-api-key`).

The models this example puts in the catalogue, with Hetzner's list prices on 2026-12-13 (EUR per million tokens):

| Platform model | Hetzner model | What it is | Context | Input | Cached input | Output |
| --- | --- | --- | --- | --- | --- | --- |
| `chat-eu` (also `chat`) | `zai-org/GLM-5.3-Flash` | chat, code, vision | 1M | 0.10 | 0.025 | 0.40 |
| `chat-large-eu` | `zai-org/GLM-5.3` | chat, code | 1M | 0.63 | 0.158 | 2.52 |
| `chat-de` | `Aleph-Alpha/Kolibri-1` | chat in German and English | 262k | 0.07 | 0.018 | 0.28 |
| `embed-eu` | `BAAI/bge-m3` | embeddings, `POST /openai/v1/embeddings` | 8k | 0.01 | | |

The chat models are served on Chat Completions, Responses and Messages. Output is capped at 65,536 tokens per
call, and Hetzner allows 100 requests a minute per model per token. Kolibri returns thinking blocks on Messages.
A model the platform does not grant is refused with `403 model_not_allowed` before Hetzner is asked. A catalogue
entry Hetzner does not serve (a misspelt or retired id) is forwarded, Hetzner answers `401`, and the caller gets a
`502` (§9.8).

## The three key modes

Hetzner has two kinds of token. An **inference token** (`hit_…`) calls the models and carries a monthly cost cap
in EUR (1.00 to 20,000.00) that Hetzner enforces. A **Hetzner API token** manages a project, and with it the
inference tokens: create, list, change the cap, read usage, delete. An account may hold **20 inference tokens**;
Hetzner support can raise that on request.

| `Hetzner:UpstreamKeys` | At Hetzner | Secrets | Use it when |
| --- | --- | --- | --- |
| `shared` (default) | Your one inference token for every request. The platform mints nothing. | `hetzner-key` | You try it out, or the platform's own limits are enough. Everyone shares one rate limit (100 requests a minute per model) and one cost cap. |
| `pool` | `PoolSize` tokens the platform mints, spreads requests over and rotates. A token that hits its cap or a rate limit is skipped until it may serve again. | `hetzner-key`, `hetzner-api-token` | Many callers: the rate limit grows with the pool, a stolen or leaked token can be rotated away (`POST /api/v1/admin/upstreams/hetzner/rotate`) with no request failing, and the token count stays fixed. |
| `registration` | One token per registration (1:1). Its cap is the registration's `tokensPerMonth` × `EurPerMillionTokens`, so Hetzner itself stops a registration that overspends. Suspend deletes it, resume mints a new one, revoking the last key deletes it. | `hetzner-key`, `hetzner-api-token` | Hard, per-app cost isolation at Hetzner and usage per registration on Hetzner's bill. Bounded by the 20-token account limit: with the account full, a new registration still gets its `aip_` key, and its requests answer `502` until there is room. |

In every mode:

- **Per-person keys come from the platform.** A developer or an app gets an `aip_` key minted by the platform
  (§8.8). The platform decides which Hetzner token, if any, a request is sent with.
- **A Hetzner key never leaves the platform.** It is not in a credential, in discovery, in an error body (one that
  would quote it is scrubbed), in a response header or in a log line. A Hetzner key in a consumer's hands would
  go around the platform's grants, limits and metering. Whether a platform may ever hand out an upstream key is an
  open question for Draft 3 and is not implemented.
- **The platform touches only its own tokens.** It labels every token it mints (`aip-platform`, `aip-upstream`,
  `aip-mode`, plus `purpose=aipp-example-10` from `Program.cs`) and only ever changes or deletes tokens with its
  labels. Your own tokens in the same Hetzner project are left alone.
- **Flipping the toggle strands nothing.** On the next start with the same `.local/`, the platform deletes the
  tokens it minted in the earlier mode (and pool members beyond a lowered `PoolSize`). Going back to `shared`, set
  `Hetzner:CleanUp=true` so the API token is still there to do it.

How the platform maps Hetzner's answers:

| Hetzner says | The caller gets |
| --- | --- |
| `429`, the token's cost cap is reached | `429 token_limit_exceeded`, `ai-platform-limit: tokensPerMonth` (§9.7). The cap's wording is not captured live yet; a pool parks a token only when Hetzner's usage confirms the cap is spent. |
| `429`, rate limit | a `429` with Hetzner's `Retry-After` |
| `401 inference error: …` (a model this key may not use) | `502`, never `invalid_credential`: the caller's key was fine. No Hetzner API call, no second request. |
| `403 resource_limit_exceeded` when minting | `502` on the request that needed the token; the platform asks Hetzner again after a minute, not on every request |
| any other error | relayed, with the key and Hetzner's model id replaced (the caller's model name instead) |

The settings, in `appsettings.json` or the environment (`Hetzner__UpstreamKeys=pool`):

| Setting | Default | Meaning |
| --- | --- | --- |
| `Hetzner:Emulated` | `false` | `true`: the kit's Hetzner emulator instead of Hetzner; no secret is asked for |
| `Hetzner:UpstreamKeys` | `shared` | `shared`, `pool` or `registration` |
| `Hetzner:PoolSize` | `2` | tokens in the pool |
| `Hetzner:CostCap` | `1.00` | EUR per month per pool token, and per registration token when no `tokensPerMonth` applies |
| `Hetzner:CleanUp` | `false` | `shared` mode: also ask for `hetzner-api-token`, so tokens of an earlier pool or registration run are deleted |
| `Hetzner:EurPerMillionTokens` | `0.40` | registration mode: the price that turns `tokensPerMonth` into a cap. 0.40 is GLM-5.3-Flash's output price, an upper bound for that model; set it from the most expensive model you grant. |
| `Example:HetznerInferencePort`, `Example:HetznerManagementPort` | `7770`, `7771` | emulated only: where the Hetzner emulator listens |

## Run without keys

`Hetzner:Emulated=true` puts the kit's Hetzner emulator behind the platform instead of Hetzner: no account, no
secret, nothing to pay. The emulator brings an inference token and an API token of its own, so no parameter asks for
a secret, and the key-mode switch works the same way: in `pool` and `registration` mode the platform mints, lists
and deletes tokens at the emulator, with the same labels.

```sh
cd examples/dotnet/10-hetzner
Hetzner__Emulated=true aspire start             # shared mode; the platform on 7778, the emulator on 7770 and 7771
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7778
aspire stop
```

`Hetzner__Emulated=true Hetzner__UpstreamKeys=pool aspire start` (or `registration`) tries another mode. The
emulator answers every catalogue model with a scripted reply that names the model.

The emulator and its hosting package (`Agentics.Extensions.Aspire.Hetzner`) are in kit release 0.4.0 and later;
`../Directory.Build.props` uses 0.5.0 by default: a plain `aspire start` takes the packages from NuGet and runs the
platform and the emulator from their published images (`ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/hetzner-emulator:0.5.0`). To build against a source checkout of the kit instead, set
`AGENTICS_AI_KIT_SOURCE` to it before `aspire start`; the emulators then run from that source too.
The conformance probe is not in a package: it runs from a kit checkout
(`<kit checkout>/tests/AIPlatform.ConformanceProbe`). Setting `AGENTICS_AI_KIT_SOURCE` to that checkout only for
the probe would also switch the example's build to it, so give the probe the path directly.

## Running against Hetzner

The options overload `WithHetzner(key, h => …)` is in kit release 0.4.0, so this builds from NuGet like the run without
keys. The live run under "What was run" was from a source checkout of the kit (branch `feat/hetzner`), before the release.

```sh
cd examples/dotnet/10-hetzner
dotnet user-secrets set Parameters:hetzner-key '<inference token>'
dotnet user-secrets set Parameters:hetzner-api-token '<Hetzner API token, read/write>'   # pool and registration only
aspire start                                    # shared mode; the platform on http://localhost:7778
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7778
aspire stop
```

Another mode: `Hetzner__UpstreamKeys=pool aspire start` (or `registration`), or change `appsettings.json`.

Ports: the platform on 7778, the dashboard on 7779, OTLP on 7776 and the resource service on 7775 (not the
`77NN` of the other examples).

The smoke client chats with every granted chat model and leaves `embed-eu` out. GLM and Kolibri reason before
they answer, so the client asks for up to 1024 output tokens and, on Messages, reads the first `text` block (the
first block is often `thinking`). A `200` with no text still fails, with a message that names reasoning as the
likely cause. The smoke client does not print its key;
to try embeddings by hand, mint a developer key as in §8.8 (or with `pks ai`) and:

```sh
curl -s http://localhost:7778/openai/v1/embeddings -H "Authorization: Bearer $AIP_KEY" \
  -H 'content-type: application/json' -d '{"model":"embed-eu","input":"Tangkraft"}'
```

## The conformance probe

```sh
AIP_PROBE_SETTLE=10 dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- \
  http://localhost:7778 --admin-user anders.berg@tangkraft.test --models chat-eu
```

`--admin-user` is the emulator's demo admin, for the kill-switch row. `--models chat-eu` keeps the run to the
cheapest model. `AIP_PROBE_SETTLE` matters in `registration` mode, where a registration's first request waits for
its token (minting takes about half a second). The probe registers three apps, so in `registration` mode it
mints three tokens at Hetzner.

## Cost

- Tokens at the list prices above; a smoke run costs a fraction of a cent.
- In `pool` and `registration` mode every token can spend up to its cap each month. With n tokens that is at
  least n × 1.00 EUR of exposure, since 1.00 is Hetzner's lowest cap.
- **Stopping the AppHost does not delete minted tokens.** On the next start in the same mode the platform adopts
  its own tokens again (state is under `.local/`); in another mode it deletes them (see above). Deleting `.local/`
  while in `pool` or `registration` leaves the platform unable to recognise its old tokens: delete those by hand. Registration tokens go when their last key is revoked or the registration is
  suspended. To remove everything, delete the tokens labelled `purpose=aipp-example-10` in the Hetzner Console or
  with the API (`GET https://api.hetzner.com/v1/inference_tokens?label_selector=purpose=aipp-example-10`, then
  `DELETE /v1/inference_tokens/{id}` for each), and delete `.local/`.
- `GET /api/v1/admin/upstreams/hetzner/native-usage` (admin) lists the platform's tokens with their month-to-date
  usage per model, by token id, never by key.

## What was run

On 2026-12-13, in `shared` mode against the real Hetzner API (one existing inference token, nothing minted), with
`aspire start` and `aspire stop` from the Aspire 17 CLI:

- Discovery answered with the four models in the catalogue, all `EU`.
- The smoke client as first written asked for 40 output tokens and read the first Messages block: the five model
  calls answered `200` with the §9.6 headers but failed on empty text (all 40 spent on reasoning; a `thinking`
  block first on Messages). With `max_tokens` 1024 and the first `text` block, the .NET, TypeScript and Go clients
  each passed **11 of 11** (OpenAI chat on `chat`, `chat-eu`, `chat-large-eu`, `chat-de`, and Messages on `chat`).
- `POST /openai/v1/embeddings` with `embed-eu`: `200`, a 1024-dimension vector, `model` echoed as `embed-eu`.
- The conformance probe with `--models chat-eu`: **MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, 0 fail**. The
  n-a rows need `--inspect` (what the upstream received) or a second stage, which a real provider cannot show.

`pool` and `registration` were not run from this example against Hetzner.

On 2026-12-14, emulated (`Hetzner__Emulated=true`) from a source checkout of the kit before its release (branch `feat/ai-upstreams`, since released as 0.4.0), one mode at a time:

| Mode | .NET smoke client | Conformance probe, `--models chat-eu` | At the emulator |
| --- | --- | --- | --- |
| `shared` | 11 of 11 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | the seeded token only |
| `pool` | 11 of 11 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | 2 tokens minted, labelled `aip-mode=pool`, `purpose=aipp-example-10` |
| `registration` | 11 of 11 | MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass | 4 tokens minted (the smoke client's registration and the probe's three) |

Every probe row has the same result as the live `shared` run above. The process listening on 7770 was the Hetzner
emulator in each run. The kit's own live tests ran both against Hetzner
(minting, all three surfaces, suspend and resume, rotation, revoke) with test tokens deleted afterwards.

From the release, on 2026-12-14: `Hetzner__Emulated=true aspire start` with `AGENTICS_AI_KIT_SOURCE` unset, so the
kit came from NuGet (`Agentics.Extensions.Aspire.*` 0.4.0) and the emulators from their published images
(`ghcr.io/pksorensen/ai-platform-emulator:0.4.0` and `ghcr.io/pksorensen/hetzner-emulator:0.4.0`, checked with `docker ps`), in
`shared` mode only: .NET smoke client 11 of 11; conformance probe (`--models chat-eu`, `AIP_PROBE_SETTLE=2`) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row
the same as the source-checkout run of that mode. The Hetzner emulator ran as a container on host ports 7770 and 7771; every model reply named it.

From kit release 0.5.0, on 2026-12-14, the same way (`Hetzner__Emulated=true aspire start`, `AGENTICS_AI_KIT_SOURCE` unset,
`Agentics.Extensions.Aspire.*` 0.5.0 from NuGet, `ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/hetzner-emulator:0.5.0` in `docker ps`), `shared` mode only: .NET smoke client 11 of 11; conformance probe
(`--models chat-eu`, `AIP_PROBE_SETTLE=2`, the probe unchanged since the 0.4.0 run) MUST 26 pass, 0 fail, 6 n-a; SHOULD 5 pass, every row the same as the 0.4.0
run. Neither got a `field_not_allowed`: they send none of the members 0.5.0 rules.
