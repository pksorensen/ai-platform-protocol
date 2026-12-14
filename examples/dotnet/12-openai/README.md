# 12 · OpenAI, with the platform holding the keys

The platform in front of the OpenAI API, as in [02](../02-openai), but with the question 02 leaves out: **how does
the platform hold its keys at OpenAI?** One switch, `OpenAI:UpstreamKeys`, chooses between one shared project key,
a pool of keys the platform mints and rotates, and one key per registration. Whatever the switch says, a consumer
gets an `aip_` platform key and nothing else (§9.2).

The kit verb is `ai.WithOpenAI(key, (OpenAIOptions o) => …)` with `o.UpstreamKeys = OpenAIUpstreamKeys.Shared |
Pool(n) | PerRegistration(...)`. Everything above and below the marked block in `Program.cs` is the same as in the
other examples. Tangkraft and its people are fictional; the models are real.

## What OpenAI offers, next to Hetzner and Anthropic

One API at `https://api.openai.com/v1`: Chat Completions, Responses and Embeddings. There is **no Messages API**,
so the catalogue offers these models on the OpenAI path only, and a Messages client gets nothing here. The models
are declared `global` (the kit's default for OpenAI; a project created with data residency would be the place to
narrow that), so the example widens the platform's boundary with `WithDataBoundary("global")`.

What sets OpenAI apart is its **organisation Admin API**, reached with an admin key (`sk-admin-…`):

| | OpenAI | Hetzner ([10](../10-hetzner)) | Anthropic ([11](../11-anthropic)) |
| --- | --- | --- | --- |
| Can the platform mint an inference key through an API? | **Yes**: a service account in a project, whose create call returns its key once | Yes: an inference token | No: keys are made in the Console |
| A hard spend limit on that key | **Yes**: monthly, in whole US cents (minimum one cent), set at creation and changeable later | Yes: a monthly cost cap in EUR (1.00 minimum) | Not through the API |
| Restrict keys to some models | Per **project**: a model allow-list (or deny-list) through the API | not used by the kit | not used by the kit |
| Disable a key | No status toggle: delete it (suspend = delete, resume = mint again) | Delete (the same) | The Admin API can set a Console-made key inactive |
| Usage and cost through the API | Usage per project, key and model; cost per day | Usage per token | Usage and cost (admin key) |
| Clean up what was created | Keys and service accounts are deleted; **projects can only be archived** | Tokens are deleted | Nothing is created |
| Can the admin key call models? | No (`403`, measured) | | No |

So OpenAI is the first upstream where the platform can manage everything itself, from the key to its spend limit to
the models it may call, with only an admin key. That is why this example defaults to `registration`: it needs no
inference key at all.

The models in the catalogue:

| Platform model | OpenAI model | Surfaces | Status on 2026-12-13 |
| --- | --- | --- | --- |
| `chat-fast` | `gpt-6.1-terra` | Chat Completions, Responses | answered `200` in the kit's live test |
| `chat` | `gpt-6.2-sol` | Chat Completions, Responses | named on OpenAI's deprecations page as the replacement for `gpt-5`; answered `200` to one direct call (model echoed), not part of the probe runs |
| `embed` | `text-embedding-3-small` | Embeddings | answered `200` in the kit's live test |

`gpt-5-mini` and `gpt-4.1-nano` are retired (OpenAI answers `404 model_not_found`, "has been deprecated"); the
platform turns that into `502` "does not serve this model" (§9.8). Prices are OpenAI's list prices; this example does
not quote them, so set `OpenAI:UsdPerMillionTokens` from the current price list if you want registration limits
that follow token counts.

## The three key modes

| `OpenAI:UpstreamKeys` | At OpenAI | Secrets | Use it when |
| --- | --- | --- | --- |
| `registration` (default) | One project the platform creates (`OpenAI:ProjectName`), its model allow-list the catalogue. In it one service account and key per registration (1:1) with a monthly hard spend limit: the registration's `tokensPerMonth` × `UsdPerMillionTokens`, or `SpendLimitUsd` without a price. Suspend deletes the key, resume mints a new one, revoking the last key deletes it. A grant change puts a drifted limit back. | `openai-admin-key` | Hard, per-app cost isolation at OpenAI and usage per registration on OpenAI's side. |
| `pool` | `PoolSize` service accounts with one key each in the platform's project, each with `SpendLimitUsd`. Requests are spread over them; a rate-limited key is skipped, a key whose limit OpenAI reports as enforcing is parked. `RotateMinutes` (or `POST /api/v1/admin/upstreams/openai/rotate`) replaces the oldest key, new key first, with no request failing. | `openai-admin-key` | Many callers, a fixed number of keys, and keys that can be rotated away. |
| `shared` | Your one project key for every request. The platform mints nothing. | `openai-key` | You already have a project key and the platform's own limits are enough. |

`registration` and `pool` need **only the admin key**: the platform mints every inference key it uses. `shared` needs
a project API key in `openai-key`, which this example does not have by default.

In every mode:

- **Per-person keys come from the platform.** A developer or an app gets an `aip_` key minted by the platform
  (§8.8). The platform decides which OpenAI key a request is sent with.
- **An OpenAI key never leaves the platform.** It is not in a credential, in discovery, in an error body (anything
  key-shaped, including OpenAI's masked `sk-svcac*******abcd`, is scrubbed, and so are organisation and project
  ids), in a response header or in a log line. Whether a platform may ever hand out an upstream key is an open
  question for Draft 3 and is not implemented.
- **The platform touches only what it created.** OpenAI projects and service accounts carry no labels, so
  ownership is the platform's own record under `.local/`: it changes or deletes only projects and service accounts
  it created and recorded, never adopts a project by name, and never touches users, invites, admin keys,
  organisation settings or any other project. The admin key is organisation-wide all the same; where that
  matters, give the platform an organisation of its own.
- **Flipping between modes strands nothing, as long as `.local/` survives.** On the next start with the same
  `.local/`, the platform's first maintenance pass (started at once, beside the first requests) deletes the service
  accounts it recorded for the earlier mode, however new they are, and clears the old keys from its credentials so
  the new mode mints its own. Until that pass has run, a credential's old key, still valid at OpenAI, may carry a
  request; the platform's own grant check covers it as always. Only an account it never recorded (a crash between
  create and save) waits until it is two minutes old, and goes on the first loop turn after that. Going to `shared`, set `OpenAI:CleanUp=true` so the admin
  key is still there to do it. Observed live on 2026-12-13: registration → pool → shared within two minutes, each
  start deleting the previous mode's accounts, the last leaving the project empty.

How the platform maps OpenAI's answers:

| OpenAI says | The caller gets |
| --- | --- |
| `404`/`403 model_not_found` | `502`: the catalogue names a model this key may not use or OpenAI no longer serves |
| `429 insufficient_quota`, or the key's spend limit | `429 token_limit_exceeded`, `ai-platform-limit: tokensPerMonth` (§9.7) |
| any other `429` | the platform's own `429` with OpenAI's `Retry-After`, without OpenAI's ids |
| any other error | relayed, with keys and ids scrubbed |

The settings, in `appsettings.json` or the environment (`OpenAI__UpstreamKeys=pool`):

| Setting | Default | Meaning |
| --- | --- | --- |
| `OpenAI:Emulated` | `false` | `true`: the kit's OpenAI organisation emulator instead of OpenAI; no secret is asked for |
| `OpenAI:UpstreamKeys` | `registration` | `registration`, `pool` or `shared` |
| `OpenAI:ProjectName` | `aipp-test-example-12` | the project the platform creates for `pool` and `registration` |
| `OpenAI:SpendLimitUsd` | `1.00` | monthly hard limit in USD on each key the platform mints (registration: when no price applies) |
| `OpenAI:UsdPerMillionTokens` | unset | registration mode: the price that turns `tokensPerMonth` into the key's limit; set it from the most expensive model you grant |
| `OpenAI:PoolSize` | `2` | keys in the pool |
| `OpenAI:RotateMinutes` | `0` | pool: replace the oldest key this often; 0 means only on demand |
| `OpenAI:CleanUp` | `false` | `shared` mode: also ask for `openai-admin-key`, so service accounts of an earlier run are deleted |
| `OpenAI:Instance` | derived | what marks this platform's service accounts (`aipp-{instance}-…`) |
| `Example:PlatformPort` | `7776` | where the platform listens |
| `Example:OpenAIPort` | `7772` | emulated only: where the OpenAI emulator listens |

## Run without keys

`OpenAI:Emulated=true` puts the kit's OpenAI organisation emulator behind the platform instead of OpenAI: no
organisation, no secret, nothing to pay, and nothing created in a real organisation. The emulator brings a project
key and an admin key, so no parameter asks for a secret, and the key-mode switch works the same way: in
`registration` and `pool` mode the platform creates its project, service accounts and keys at the emulator.

```sh
cd examples/dotnet/12-openai
OpenAI__Emulated=true aspire start              # registration mode; the platform on 7776, the emulator on 7772
AIP_PROBE_SETTLE=2 dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- \
  http://localhost:7776 --admin-user anders.berg@tangkraft.test --models chat-fast
aspire stop
```

`OpenAI__Emulated=true OpenAI__UpstreamKeys=pool aspire start` (or `shared`) tries another mode. The emulator refuses
`max_tokens` on these models with the same `400` as OpenAI, so the smoke clients fail there too (see below).

The emulator and its hosting package (`Agentics.Extensions.Aspire.OpenAIOrganization`) are in kit release 0.4.0 and later;
`../Directory.Build.props` uses 0.5.0 by default: a plain `aspire start` takes the packages from NuGet and runs the
platform and the emulator from their published images (`ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/openai-emulator:0.5.0`). To build against a source checkout of the kit instead, set
`AGENTICS_AI_KIT_SOURCE` to it before `aspire start`; the emulators then run from that source too.
The conformance probe is not in a package: it runs from a kit checkout
(`<kit checkout>/tests/AIPlatform.ConformanceProbe`). Setting `AGENTICS_AI_KIT_SOURCE` to that checkout only for
the probe would also switch the example's build to it, so give the probe the path directly.

## Running against OpenAI

The options overload `WithOpenAI(key, o => …)` is in kit release 0.4.0, so this builds from NuGet like the run without
keys. The live run under "What was run" was from a source checkout of the kit (branch `feat/openai`), before the release.

**Starting this example in `pool` or `registration` mode creates a real OpenAI project and service accounts in the
organisation of the admin key.** Use an organisation where that is acceptable.

```sh
cd examples/dotnet/12-openai
dotnet user-secrets set Parameters:openai-admin-key '<organisation admin key>'   # pool and registration
dotnet user-secrets set Parameters:openai-key '<project API key>'                # shared only
aspire start                                    # registration mode; the platform on http://localhost:7776
# … the probe below …
aspire stop
```

Another mode: `OpenAI__UpstreamKeys=pool aspire start` (or `shared`), or change `appsettings.json`.

Ports: the platform on 7776 (`Example__PlatformPort` moves it), the dashboard on 7774, OTLP on 7775 and the resource
service on 7778. These overlap example 10's ports, so 12 cannot run at the same time as 10; it can run beside 11, but not when
either is emulated (12's emulator takes 11's dashboard port 7772, and 11's takes 12's dashboard port 7774).
The dashboard, OTLP and resource-service ports are in `Properties/launchSettings.json`; edit them there to move them.

**The smoke clients do not work against this example yet.** They send `max_tokens` on Chat Completions, and OpenAI's
current chat models refuse it (`400 unsupported_parameter`, "Use 'max_completion_tokens' instead", measured on
`gpt-6.1-terra`). The platform relays that `400`. Until the clients send `max_completion_tokens` to an OpenAI
upstream, try a chat by hand with a developer key minted as in §8.8 (or with `pks ai`):

```sh
curl -s http://localhost:7776/openai/v1/chat/completions -H "Authorization: Bearer $AIP_KEY" \
  -H 'content-type: application/json' \
  -d '{"model":"chat-fast","messages":[{"role":"user","content":"Say hello to Tangkraft."}],"max_completion_tokens":256}'
curl -s http://localhost:7776/openai/v1/embeddings -H "Authorization: Bearer $AIP_KEY" \
  -H 'content-type: application/json' -d '{"model":"embed","input":"Tangkraft"}'
```

## The conformance probe

The probe sends no output limit on the OpenAI path (neither `max_tokens` nor `max_completion_tokens`), so OpenAI's
chat models accept its calls and it runs here:

```sh
AIP_PROBE_SETTLE=10 dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- \
  http://localhost:7776 --admin-user anders.berg@tangkraft.test --models chat-fast
```

`--admin-user` is the emulator's demo admin, for the kill-switch row. `--models chat-fast` keeps the run to the
cheapest model. `AIP_PROBE_SETTLE` matters in `registration` mode, where a registration's first request waits for
its key (minting took 2 to 4 seconds in the kit's live test, and the first request on a new key answered `200`
with no wait for propagation). The probe registers three apps, so in `registration` mode it mints three service
accounts. `--models` limits the probe's model calls to `chat-fast`, so `chat` (`gpt-6.2-sol`) is not called. The
Messages rows are not judged (n-a): no model here speaks `anthropic.messages`, so discovery does not list it in
`models.protocols`. That needs the probe from kit commit `25bf0b0` or later; an older probe tests the Anthropic
surface whenever discovery echoes `inference.anthropic.baseUrl` (which §8.1 requires always) and reports a false
`D9.3-4` FAIL (`GET {anthropic}/v1/models` → `404`).

Result on 2026-12-13, the same in all three modes: **MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass.** The n-a rows
need `--inspect` (not available against a real upstream), an Anthropic model, two granted models, or a boundary,
approval policy or second stage this catalogue cannot provoke.

## Cost

- Tokens at OpenAI's list prices. The probe asks "Say hello." with no output limit, so a reasoning model decides
  how long it thinks; a probe run on `chat-fast` is a few dozen short calls. Measured on 2026-12-13: six probe runs
  plus direct measurement calls came to about $0.004 in OpenAI's costs API (which lags by 15 minutes or more and
  had not posted all of it), an estimate of well under $0.05 in all. `gpt-6.1-terra`'s implied price was $1 per
  million input and $5 per million output tokens; `gpt-6.2-sol`'s output $10 per million.
- Every key the platform mints can spend up to its limit each month: with n keys that is n × `SpendLimitUsd` of
  exposure (n = `PoolSize` in `pool`, the number of live registrations in `registration`). The limits are set
  through the API; that OpenAI then enforces them is documented, not yet observed live (a one-cent key stayed `inactive` and kept
  answering `200` after about $0.0003 of calls; usage posts with a lag of 15 minutes or more, so the limit cannot
  bite sooner than that).
- **Stopping the AppHost deletes nothing.** On the next start with the same `.local/` the platform finds its own
  project and service accounts again. Registration keys go when their last `aip_` key is revoked or the
  registration is suspended.
- **The platform never archives the project it creates for `pool` and `registration`**, and OpenAI projects cannot
  be deleted. **Deleting `.local/` strands them**: the platform no longer recognises its old project or service
  accounts (it never adopts a project by name), and the next start creates a new project with the same name. To
  clean up, in the OpenAI dashboard (or the Admin API): open the `aipp-test-example-12` project, delete its API
  keys and service accounts, archive the project, and then delete `.local/`.
- `GET /api/v1/admin/upstreams/openai/native-usage` (admin) gives month-to-date usage and cost per platform key,
  from OpenAI's usage and cost APIs, by key id, never by key. OpenAI's usage lags by minutes.

## What was run

On 2026-12-13, against the real OpenAI API with `chat-fast` only, in throwaway `aipp-test-*` projects:

- **Run 1 (kit `b1b2029`)**: the probe in `registration`, `pool` (2) and `shared` (a key minted for the run in its
  own project): MUST 21 pass, 1 fail (`D9.3-4`, the probe false positive above), 10 n-a; SHOULD 5 pass. The mode
  switches left young service accounts behind until a later start, which led to the flip fix.
- **Run 2 (kit `25bf0b0`)**: the same three modes in a row on one `.local/`: MUST 20 pass, 0 fail, 12 n-a; SHOULD
  5 pass in each. `pool` deleted the three registration accounts at start (40 to 60 seconds old), `shared` with
  `CleanUp=true` deleted the two pool accounts, and the project was empty afterwards.

After each run every key and service account was deleted, the projects were archived, `.local/` (which holds the
minted keys) was deleted, and the organisation's only other project was unchanged. No `sk-` string and no project
or organisation id appeared in a probe output, an emulator or CLI log, or the dashboard database. The kit's own live
test (`tests/AIPlatform.Emulator.Tests/OpenAILiveTests.cs`) covers minting, the model allow-list, a one-cent spend
limit, Responses and embeddings, a retired model as `502`, suspend and resume, and pool rotation.

### Emulated

On 2026-12-14, emulated (`OpenAI__Emulated=true`) from a source checkout of the kit before its release (branch `feat/ai-upstreams`, since released as 0.4.0), one mode at a time:

| Mode | Conformance probe, `--models chat-fast` | .NET smoke client | At the emulator |
| --- | --- | --- | --- |
| `registration` | MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass | 7 of 9: both chat calls `400` on `max_tokens`, as against OpenAI | project `aipp-test-example-12`, 4 service accounts (the smoke client's registration and the probe's three) |
| `pool` | MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass | 7 of 9, the same two | the same project, 2 service accounts |
| `shared` | MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass | 7 of 9, the same two | no project created |

Every probe row has the same result as the live runs above. The process listening on 7772 was the OpenAI
emulator in each run.

From the release, on 2026-12-14: `OpenAI__Emulated=true aspire start` with `AGENTICS_AI_KIT_SOURCE` unset, so the
kit came from NuGet (`Agentics.Extensions.Aspire.*` 0.4.0) and the emulators from their published images
(`ghcr.io/pksorensen/ai-platform-emulator:0.4.0` and `ghcr.io/pksorensen/openai-emulator:0.4.0`, checked with `docker ps`), in
`registration` mode only: .NET smoke client 7 of 9 (the same two `max_tokens` calls); conformance probe (`--models chat-fast`, `AIP_PROBE_SETTLE=2`) MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass, every row
the same as the source-checkout run of that mode. At the emulator: project `aipp-test-example-12` and 4 service accounts, as above.

From kit release 0.5.0, on 2026-12-14, the same way (`OpenAI__Emulated=true aspire start`, `AGENTICS_AI_KIT_SOURCE` unset,
`Agentics.Extensions.Aspire.*` 0.5.0 from NuGet, `ghcr.io/pksorensen/ai-platform-emulator:0.5.0` and
`ghcr.io/pksorensen/openai-emulator:0.5.0` in `docker ps`), `registration` mode only: .NET smoke client 7 of 9 (the same two `max_tokens` calls, refused by the emulator as by OpenAI, not by the platform); conformance probe
(`--models chat-fast`, `AIP_PROBE_SETTLE=2`, the probe unchanged since the 0.4.0 run) MUST 20 pass, 0 fail, 12 n-a; SHOULD 5 pass, every row the same as the 0.4.0
run. Neither got a `field_not_allowed`: they send none of the members 0.5.0 rules. With a key of its own, Chat Completions answered `200` with `user` and `safety_identifier` (not refused; 0.5.0 removes them, which was not checked at the emulator) and `400 field_not_allowed` (`error.param` `service_tier`, `store`) with `service_tier: "priority"` or `store: true`.
