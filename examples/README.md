# Examples

Runnable examples that test whether [ai-platform/1](../draft/ai-platform-1.md) points the right way.
Phase 1 is plain model routing: a platform in front of one or more model services, and one client
per language that signs in, gets a key and calls a model on both the OpenAI and the Anthropic path.

Every example is an [Aspire](https://aspire.dev) AppHost that runs a local platform (the Agentics
`AIPlatform.Emulator`, from the Agentics hosting kit) with a model source behind it. **The examples are
identical apart from the model-source block** marked in each AppHost. Everything in them is
fictional: Tangkraft and `*.tangkraft.test` do not exist. (One exception to "identical": 04 also starts
the Foundry emulator it routes to, above the block.)

## Status

| Example | What it shows | .NET | Emulated (no key) | TypeScript | Go |
| --- | --- | --- | --- | --- | --- |
| [01-fake-llm](dotnet/01-fake-llm) | A scripted model inside the platform: no key, no network | works | needs none | works | works |
| [02-openai](dotnet/02-openai) | OpenAI behind the platform; the boundary widened to `US` | needs key | no | needs key | needs key |
| [03-vercel-ai-gateway](dotnet/03-vercel-ai-gateway) | A routing gateway: `global` geography; one model on both OpenAI and Messages | needs key | no | needs key | needs key |
| [04-foundry](dotnet/04-foundry) | Foundry (emulated): an upstream key per platform key, mirrored | works | yes: the Foundry emulator | not yet | not yet |
| [05-scaleway](dotnet/05-scaleway) | Scaleway Generative APIs (EU) | needs key | no | needs key | needs key |
| [06-hetzner](dotnet/06-hetzner) | Hetzner Inference API (EU) | needs key | no | needs key | needs key |
| [07-multi-provider](dotnet/07-multi-provider) | Several upstreams behind one catalogue, routed per model | works | needs none (keyed upstreams optional) | works | works |
| [08-litellm](dotnet/08-litellm) | A LiteLLM proxy between the platform and a provider: one virtual key in the proxy per platform key | needs key | no | not yet | not yet |
| [09-foundry-apim](dotnet/09-foundry-apim) | `aspire deploy` to Azure: API Management as the origin, Foundry behind it, the control plane on Container Apps | not yet deployed | locally, like 01 | not yet | not yet |
| [10-hetzner](dotnet/10-hetzner) | Hetzner with the platform holding the keys: one shared token, a pool, or one per registration | works (`shared` mode) | works: `Hetzner__Emulated=true`, all three modes | not yet | not yet |
| [11-anthropic](dotnet/11-anthropic) | Anthropic with the platform holding the keys: one shared key or a pool of Console-made keys, a user profile per registration | works (`shared` mode, attribution on, `chat-fast` only) | works: `Anthropic__Emulated=true`, `shared` and `pool` | not yet | not yet |
| [12-openai](dotnet/12-openai) | OpenAI with the platform holding the keys: one key per registration with a hard spend limit (default), a pool, or one shared key; only an admin key needed | probe passed in all three modes; smoke clients not yet (`max_tokens`) | probe passed: `OpenAI__Emulated=true`, all three modes; smoke 7 of 9 (`max_tokens`, as live) | not yet | not yet |
| [13-vercel](dotnet/13-vercel) | Vercel AI Gateway as the upstream: one shared gateway key or a pool, the catalogue checked at start, the caller unable to steer the gateway; free-tier models | works (shared, free tier; see its README) | works: `Vercel__Emulated=true`, `shared` and `pool`; the probe needs `Vercel__EmulatorPaidPlan=true` | not yet | not yet |

- **works**: started with `aspire start`, and the .NET, TypeScript and Go smoke clients passed against it (one
  exception: 04 was smoke-tested with the .NET client only).
- **needs key**: compiles (.NET `dotnet build`, TypeScript `tsc`, Go `go vet`) but has not been run, because
  it calls a paid API. Give it a key and it is expected to work the same way; that has not been proven.
- **Emulated (no key)**: the example has a switch that puts the kit's emulator of its upstream behind the
  platform, so it runs with no account and no secret. 10–13 were run that way on 2026-12-14 from a source
  checkout of the kit before its release (branch `feat/ai-upstreams`), with the .NET smoke client (not the
  TypeScript and Go ones) and the conformance probe, and again the same day from kit release 0.4.0 (NuGet packages,
  emulators from their `ghcr.io/pksorensen/*-emulator:0.4.0` images) in each example's default key mode (13 with its paid plan), and once more from
  kit release 0.5.0 (`:0.5.0` images) in the same modes. All three runs gave
  the same probe result row by row, and the same as their live runs where one exists ([CONFORMANCE-MATRIX.md](CONFORMANCE-MATRIX.md#examples-1013-live-and-emulated)). Each README's
  "Run without keys" is the first way to start it.
- **not yet**: the Foundry emulator's hosting integration (04) and the LiteLLM verbs (08) are not exported to
  TypeScript and Go AppHosts yet.

10 uses the Hetzner options overload and the Hetzner emulator from kit release 0.4.0 (the live run below was
from a source checkout, on `feat/hetzner`). It was run in its `shared` mode
against Hetzner: the conformance probe passed every MUST it could judge on `chat-eu`, and the .NET, TypeScript and
Go smoke clients passed 11 of 11 (they give reasoning models 1024 output tokens and read the first `text` block on
Messages; with 40 tokens and the first block they failed on empty text). Its README has the details. Its
`pool` and `registration` modes mint inference tokens at Hetzner and were not run from the example.

11 uses the Anthropic options overload and the Anthropic emulator from kit release 0.4.0 (the live run below was
from a source checkout, on `feat/anthropic`). It was run in `shared` mode
with attribution on against the Anthropic API, and the .NET, TypeScript and Go smoke clients each passed 8 of 8 with
`AIP_MODELS=chat-fast` (one OpenAI chat call through Anthropic's compatibility endpoint and one Messages call, both
on Haiku). The conformance probe passed 26 MUSTs with 0 fails in shared mode with attribution on and off and in a
pool of one key. The
Anthropic API cannot create keys, so there is a shared key or a pool of keys made in the Console, and no key per
registration; a user profile per registration is the separation instead. Its README has the details.

12 uses the OpenAI options overload and the OpenAI emulator from kit release 0.4.0 (the live run below was
from a source checkout, on `feat/openai`). OpenAI's Admin API lets the
platform mint every key it uses: in the default `registration` mode it creates one project (`aipp-test-example-12`)
with the catalogue as its model allow-list and one service account per registration whose key carries a monthly hard
spend limit, so the example needs only an admin key (`openai-admin-key`; `shared` mode needs `openai-key` instead).
On 2026-12-13 the conformance probe ran against OpenAI in `registration`, `pool` and `shared` in a row on one
`.local/` (MUST 20 pass, 0 fail in each), and the platform cleaned up the accounts a mode flip left behind. The smoke
clients do not pass against it yet, because they send `max_tokens` and OpenAI's current chat models answer `400`
for that; the conformance probe sends no output limit on the OpenAI path and is the way to try it. Its README has the details.

13 uses the Vercel options overload and the Vercel emulator from kit release 0.4.0 (the live run below was
from a source checkout, on `feat/vercel`). Vercel holds the relationships with
the model makers; the platform stays the only issuer of per-person keys, holds one AI Gateway key (`vercel-key`) or a
pool of them, refuses a caller's gateway routing options (`400 field_not_allowed` since kit release 0.5.0; 0.4.0
removed them), removes the gateway's routing metadata, and checks every model
against the gateway's public catalogue at start. There is no key per registration: minting AI Gateway keys needs a
Vercel account access token. Its catalogue is free-tier models (`openai/gpt-5-mini`, `mistral/mistral-small`,
`mistral/mistral-embed`), which answered `200` when called directly at the gateway. It was run in `shared` mode:
the conformance probe's only fails were the free tier's 5 requests a minute, and each of those rows passed when
paced by hand. `pool` mode was not run. Its README has the details.

09 runs locally like 01. Its point is `aspire deploy`, which needs an Azure resource group and costs money while
it stands (API Management Basic v2 alone is about $0.27 an hour); `aspire publish` and an `az deployment group
what-if` of the generated Bicep have been run, a deployment has not. Its README has the settings, the costs and a
teardown script.

08 needs Docker (it runs the proxy and a Postgres for it) and two secrets: `scaleway-key` and `litellm-master`,
a value of your own that starts with `sk-`. As committed it has only been compiled. A copy of it with the ports
moved and the provider's address pointed at a local stand-in was started with the real proxy image
(`ghcr.io/berriai/litellm:v1.113.4`, pinned by digest), and the .NET smoke client passed against it (9 checks;
the Messages call is skipped because the model is chat-only). It has not been run against Scaleway.

07 runs keyless with two fake upstreams (`fake-se`, `fake-de`) that answer differently, so the smoke
output shows each model reaching its own upstream. Scaleway and Hetzner join the catalogue when their
key is set (`Parameters__scaleway-key`, `Parameters__hetzner-key`); without one the example never asks.

## Thin platform: the data-plane modes (experimental)

Phase 2 asks how little of the platform has to sit in the request path when an organisation already runs a
gateway. Two switches per upstream, both .NET only and both on an unreleased branch of the kit
(`feat/thin-platform-v1`):

- **data plane**: `full` (the platform parses the request, rewrites the model name, meters tokens) or
  `passthrough` (it checks the key, the grant and the limits from memory and forwards the bytes unparsed);
- **native keys**: whether the upstream keeps a key of its own for every platform key, created through the
  upstream's key API with the same model scope and limits (`mirrored`), or even the same value (`caller`).

The kit has a probe for the data-plane requirements of §9 (`tests/AIPlatform.ConformanceProbe`, 32 MUST and
5 SHOULD rows). The table is what it measured per upstream on 2026-12-13. **No row was run against a real paid
service**: the provider is a local stand-in everywhere, and in the LiteLLM rows the proxy is the real container
with a stand-in provider behind it. n-a means the probe could not judge a row in that setup, not that it passed.

| Upstream | Kit verb | Data plane | Keys upstream | MUST pass / fail / n-a | SHOULD pass / fail / n-a | Failing rows |
| --- | --- | --- | --- | --- | --- | --- |
| Scripted model inside the platform | `WithFakeLlm` | full | none | 25 / 0 / 7 | 4 / 0 / 1 | |
| Stand-in gateway | `WithOpenAICompatible` | full | one shared | 31 / 0 / 1 | 5 / 0 / 0 | |
| Stand-in gateway | `WithDataPlane(…, Passthrough)` | passthrough | one shared | 29 / 1 / 2 | 2 / 2 / 1 | D9.7-1; D9.4-4, D9.4-5 |
| Stand-in gateway | `WithNativeKeys(…, "fake-gateway")` | passthrough | mirrored | 30 / 1 / 1 | 2 / 3 / 0 | D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| Stand-in gateway | `WithNativeKeys(…, keys: Caller)` | passthrough | the caller's own | 29 / 2 / 1 | 2 / 3 / 0 | D9.2-4, D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| LiteLLM, run by the AppHost | `AsLiteLlm` | full | mirrored | 22 / 0 / 10 | 5 / 0 / 0 | |
| LiteLLM, run by the AppHost | `AsLiteLlm`, `DataPlane = Passthrough` | passthrough | mirrored | 21 / 1 / 10 | 2 / 3 / 0 | D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| LiteLLM, Messages translated by the proxy | `AsLiteLlm`, `TranslatedMessages = true` | full | mirrored | 25 / 1 / 6 | 5 / 0 / 0 | D9.1-2 |
| LiteLLM, Messages translated by the proxy | the same, passthrough | passthrough | mirrored | 24 / 2 / 6 | 2 / 3 / 0 | D9.1-2, D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| LiteLLM, already running with a `model_list` of its own | `WithLiteLlmCatalog` | full | mirrored | 22 / 0 / 10 | 5 / 0 / 0 | |
| LiteLLM, already running, Messages translated | `WithLiteLlmCatalog`, `TranslatedMessages = true` | passthrough | mirrored | 24 / 2 / 6 | 2 / 3 / 0 | D9.1-2, D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| OpenAI (stand-in) | `WithOpenAI` | full | one shared | 23 / 2 / 7 | 5 / 0 / 0 | D9.5-1, D9.5-2 |
| OpenAI (stand-in, with its Admin API) | `WithOpenAIProjects` | full | a project and key per registration | 23 / 2 / 7 | 5 / 0 / 0 | D9.5-1, D9.5-2 |
| OpenAI (stand-in, with its Admin API) | `WithOpenAIProjects` | passthrough | a project and key per registration | 22 / 3 / 7 | 2 / 3 / 0 | D9.5-1, D9.5-2, D9.7-1; D9.4-4, D9.4-5, D9.7-3 |
| Hosted routing gateway (stand-in) | `WithVercelAIGateway` | full | one shared | 28 / 2 / 2 | 5 / 0 / 0 | D9.5-1, D9.5-2 |
| Hosted routing gateway (stand-in) | `WithVercelAIGateway` | passthrough | one shared | 26 / 3 / 3 | 2 / 2 / 1 | D9.5-1, D9.5-2, D9.7-1; D9.4-4, D9.4-5 |
| Anthropic Messages API (stand-in) | `WithAnthropic` | full | one shared | 21 / 2 / 9 | 2 / 0 / 3 | D9.5-1, D9.5-2 |
| Anthropic Messages API (stand-in) | `WithAnthropic` | passthrough | one shared | 19 / 3 / 10 | 1 / 0 / 4 | D9.5-1, D9.5-2, D9.7-1 |
| Azure API Management in front of Foundry | `WithAzureApiManagement` | the gateway is the origin | a subscription per platform key | not run | not run | |

What the failing rows are:

- **D9.4-4, D9.4-5** (§9.4 SHOULD): under passthrough the response's `model` is the upstream's name, not the
  name the caller sent.
- **D9.5-1, D9.5-2** (§9.5; the probe calls it a MUST, the section has no keyword, see [F17](FINDINGS.md)):
  project, app, stage and developer are not sent to an upstream a third party runs. That is a choice of the
  kit, see [F3](FINDINGS.md).
- **D9.7-1, D9.7-3** (§9.7): under passthrough with one shared key the platform's token limit never bit; with a
  key per credential the upstream enforced it, but answered in its own words, without `token_limit_exceeded`
  and without the limit header.
- **D9.2-4** (§9.2 MUST): with `keys: Caller` the caller's key reaches the upstream, by construction.
- **D9.1-2** (§9.1 MUST): the proxy's translated Messages path did not serve `count_tokens` for a provider that
  only speaks the OpenAI API.

The full matrix, row by row and with what the probe saw for every failing cell, is in
[CONFORMANCE-MATRIX.md](CONFORMANCE-MATRIX.md). What it means for the spec is in [FINDINGS.md](FINDINGS.md)
(F12 to F24) and, as proposed changes with deployment topologies and migration paths, in
[DRAFT-3-PROPOSALS.md](DRAFT-3-PROPOSALS.md).

Four limits of the table itself. Every row was probed on one harness AppHost (example 07's catalogue plus the
upstream of the row, model by model), not on the numbered examples: the LiteLLM rows use the verbs of
[08-litellm](dotnet/08-litellm) but are not a run of it. The stand-in rows for the hosted gateway and the OpenAI shared key were run
through `WithOpenAICompatible` at a local address, because the named verbs hard-code the real host. In the
LiteLLM rows the provider is two hops from the platform and the probe's marker did not cross the proxy, so
D9.1-3, D9.2-4 and D9.5-1 to D9.5-3 are n-a there. And the Azure API Management row is a design with policy
files and unit tests against a stand-in for Resource Manager; nothing was loaded into an API Management instance.

## The smoke clients

[client/dotnet](client/dotnet/smoke.cs), [client/ts](client/ts/smoke.ts) and [client/go](client/go/smoke.go)
do the same thing in the same order with plain HTTP, no SDK:

1. discovery: `GET /.well-known/ai-platform` (§6);
2. sign-in with the device flow (§7.1), endpoints from the issuer's OpenID configuration because the
   platform is not brokered;
3. create a project, an app and the `dev` stage with one role per catalogue model plus `chat`, and mint
   a developer key (§8.5–§8.8);
4. `GET {openai}/models`, which must list the grant (§9.3);
5. one chat completion per granted model on the OpenAI path, and one Messages call on the Anthropic path;
6. on every call, the §9.6 response headers: the served geography and the charged project, app and stage.

`AIP_MODELS=a,b` limits step 5 to those roles (the grant still asks for every model), for an upstream that bills
per call. A catalogue model called `chat` is asked for once, not twice.

It prints a pass/fail table and exits non-zero on a failure:

```
ai-platform/1 smoke (.NET) against http://localhost:7707
  pass  discovery                                contract ai-platform/1, platform "Tangkraft AI"
  pass  sign-in (device flow)                    mikkel.lund@tangkraft.test (approved through the emulator's demo extension)
  pass  catalogue (GET /api/v1/models)           chat-eu [SE], chat-large-de [DE]
  pass  grant (PUT …/stages/dev)                 status active
  pass  developer key (POST …/credentials)       aip_… (a platform key)
  pass  GET openai/v1/models = the grant (§9.3)  chat, chat-eu, chat-large-de
  pass  openai chat · chat                       "Hello from fake-se (fake-chat) over openai.chat." [ai-platform-geography: SE; smoke/smoke-client/dev]
  pass  openai chat · chat-eu                    "Hello from fake-se (fake-chat) over openai.chat." [ai-platform-geography: SE; smoke/smoke-client/dev]
  pass  openai chat · chat-large-de              "fake-de (fake-chat-large) answers: Say hello to chat-large-de." [ai-platform-geography: DE; smoke/smoke-client/dev]
  pass  anthropic messages · chat                "Hello from fake-se (fake-chat) over anthropic.messages." [ai-platform-geography: SE; smoke/smoke-client/dev]
  10 checks, all passed
```

The device flow needs a person to approve the code. Against the emulator the clients approve it
themselves through the emulator's demo extension (`POST /x/agentics/demo/device/approve`), which is
advertised under `extensions.agentics` in discovery and which a real platform does not have. Against
any other platform they print the code and wait.

## Running

You need the .NET 10 SDK and the Aspire 17 CLI; Node.js 20.19+ for TypeScript; Go 1.26+ for the Go
AppHosts (the Go smoke client needs only 1.22).

### The hosting kit

The examples use the Agentics hosting kit (`Agentics.Extensions.Aspire.AI`). The model-source verbs they
call (`WithFakeLlm`, `WithOpenAI`, `WithVercelAIGateway`, `WithScaleway`, `WithHetzner`,
`WithOpenAICompatible`, `WithDataBoundary`, and for 08 `AsLiteLlm`), the upstream packages 10–13 use
(`Agentics.Extensions.Aspire.Hetzner`, `.Anthropic`, `.OpenAIOrganization`, `.VercelAIGateway`) and their
emulators are in kit release **0.4.0** and later. Release **0.5.0** adds the request-member rules (a member that
changes region, retention, price or routing is `400 field_not_allowed`; `user`, `safety_identifier`,
`metadata.user_id` and `user_profile_id` are removed, on both data planes). `dotnet/Directory.Build.props` defaults
to 0.5.0, so a plain `aspire start`
takes the packages from NuGet and runs the platform and upstream emulators from their published images
(`ghcr.io/pksorensen/ai-platform-emulator`, `hetzner-emulator`, `anthropic-emulator`, `openai-emulator`,
`vercel-ai-gateway-emulator`, each at `0.5.0`). `-p:AgenticsAiKitVersion=<version>` picks another release.

A source checkout of the kit is the alternative, for trying unreleased kit changes:

```sh
export AGENTICS_AI_KIT_SOURCE=/path/to/kit      # .NET: project references; all: the emulators from source
./use-kit.sh "$AGENTICS_AI_KIT_SOURCE"          # TypeScript and Go: point aspire.config.json at the kit's project
```

`aspire.config.json` names its integrations under `packages`, as a NuGet version or a path to a `.csproj`,
and takes no variables, so `use-kit.sh` rewrites those values: every `Agentics.Extensions.Aspire.<Name>` entry
becomes the version or the kit's `src/Aspire.Hosting.<Name>/Aspire.Hosting.<Name>.csproj`. The committed value is
`0.5.0`, the release; the TypeScript and Go AppHosts have so far only been run against a source checkout. Run
`./use-kit.sh --nuget 0.5.0` to go back before committing.

The conformance probe is not in a package: run it from a kit checkout
(`dotnet run --project <kit checkout>/tests/AIPlatform.ConformanceProbe -- <platform URL> …`), without setting
`AGENTICS_AI_KIT_SOURCE` for it, which would switch the .NET examples' build to that checkout.

### .NET

```sh
cd dotnet/01-fake-llm
aspire start                 # or: aspire run
dotnet run ../../client/dotnet/smoke.cs -- http://localhost:7701
aspire stop
```

### TypeScript

```sh
cd typescript/01-fake-llm
npm install
aspire start
(cd ../../client/ts && npm install && npx tsx smoke.ts http://localhost:7701)
aspire stop
```

### Go

```sh
cd go/01-fake-llm
aspire start                 # `go run .` does not work: the SDK under .aspire/modules is generated by aspire
(cd ../../client/go && go run . http://localhost:7701)
aspire stop
```

Each example's platform listens on `http://localhost:77NN` (NN is the example number; 09 uses 7770, 10 uses
7778, 11 uses 7771, 12 uses 7776 and 13 uses 7773) in every language, so any client works against any AppHost. 10–13 need no key with `<Name>__Emulated=true` (`Hetzner`, `Anthropic`, `OpenAI`,
`Vercel`); without it, keys for 02, 03, 05, 06, 08, 10, 11, 12 and 13 are Aspire parameters
marked secret (`openai-key`, `vercel-ai-gateway-key`, `scaleway-key`, `hetzner-key`; 08 also `litellm-master`; 10 also
`hetzner-api-token` in its `pool` and `registration` modes; 11 `anthropic-key`; 12 `openai-admin-key` in its `pool` and
`registration` modes, `openai-key` in `shared`; 13 `vercel-key`, and `vercel-key-2` … in `pool`): set them as
`Parameters__openai-key` in the environment, with `dotnet user-secrets set Parameters:openai-key …` (.NET
AppHosts only), or in the dashboard when Aspire asks. 07 in TypeScript and Go looks only at the environment
to decide whether a keyed upstream joins. The provider key reaches only the platform; clients only ever hold an
`aip_` platform key (§9.2).

Ports of the .NET AppHosts (platform from `Program.cs`, the rest from `Properties/launchSettings.json`):

| Example | Platform | Dashboard | OTLP | Resource service | Upstream emulator (emulated only) |
| --- | --- | --- | --- | --- | --- |
| 01–08 | 7701–7708 (04 also the Foundry emulator on 7714) | 177N0 | 177N1 | 177N2 | |
| 09-foundry-apim | 7770 | 7771 | 7772 | 7773 | |
| 10-hetzner | 7778 | 7779 | 7776 | 7775 | 7770 (inference), 7771 (management) |
| 11-anthropic | 7771 | 7772 | 7773 | 7770 | 7774 |
| 12-openai | 7776 | 7774 | 7775 | 7778 | 7772 |
| 13-vercel | 7773 | 7774 | 7772 | 7779 | 7775 |

01–08 can run side by side. 09–13 share the range 7770–7779 and overlap: **run one of them at a time**. Against the
real services, the pairs that share no port are 09 with 10, 09 with 12, 10 with 11, and 11 with 12; 13 overlaps every
other one. Emulated, every pair overlaps. Port 7777 is used by none of them.

The platform keeps its state (projects, keys, usage) under `.local/` in the example's directory. Delete it
for a clean start.

## Findings

What these examples taught about the spec is in [FINDINGS.md](FINDINGS.md). What we propose to change in
Draft 3 because of it is in [DRAFT-3-PROPOSALS.md](DRAFT-3-PROPOSALS.md).
