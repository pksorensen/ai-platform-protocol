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

| Example | What it shows | .NET | TypeScript | Go |
| --- | --- | --- | --- | --- |
| [01-fake-llm](dotnet/01-fake-llm) | A scripted model inside the platform: no key, no network | works | works | works |
| [02-openai](dotnet/02-openai) | OpenAI behind the platform; the boundary widened to `US` | needs key | needs key | needs key |
| [03-vercel-ai-gateway](dotnet/03-vercel-ai-gateway) | A routing gateway: `global` geography; one model on both OpenAI and Messages | needs key | needs key | needs key |
| [04-foundry](dotnet/04-foundry) | Foundry (emulated): an upstream key per platform key, mirrored | works | not yet | not yet |
| [05-scaleway](dotnet/05-scaleway) | Scaleway Generative APIs (EU) | needs key | needs key | needs key |
| [06-hetzner](dotnet/06-hetzner) | Hetzner Inference API (EU) | needs key | needs key | needs key |
| [07-multi-provider](dotnet/07-multi-provider) | Several upstreams behind one catalogue, routed per model | works | works | works |

- **works**: started with `aspire start`, and the .NET, TypeScript and Go smoke clients passed against it (one
  exception: 04 was smoke-tested with the .NET client only).
- **needs key**: compiles (.NET `dotnet build`, TypeScript `tsc`, Go `go vet`) but has not been run, because
  it calls a paid API. Give it a key and it is expected to work the same way; that has not been proven.
- **not yet**: the Foundry emulator's hosting integration is not exported to TypeScript and Go AppHosts yet.

07 runs keyless with two fake upstreams (`fake-se`, `fake-de`) that answer differently, so the smoke
output shows each model reaching its own upstream. Scaleway and Hetzner join the catalogue when their
key is set (`Parameters__scaleway-key`, `Parameters__hetzner-key`); without one the example never asks.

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
`WithOpenAICompatible`, `WithDataBoundary`) and the TypeScript/Go exports are **not in a published release
yet**, so for now the examples run against a source checkout of the kit:

```sh
export AGENTICS_AI_KIT_SOURCE=/path/to/kit      # .NET: project references; all: the emulator from source
./use-kit.sh "$AGENTICS_AI_KIT_SOURCE"          # TypeScript and Go: point aspire.config.json at the kit's project
```

`aspire.config.json` names its integrations under `packages`, as a NuGet version or a path to a `.csproj`,
and takes no variables, so `use-kit.sh` rewrites that one value. The committed value, `0.4.0`, is a
placeholder for a kit release that does not exist yet; the TypeScript and Go AppHosts have only been run
against a source checkout. Run `./use-kit.sh --nuget <version>` to go back before committing. Once the kit is
released, .NET users pass `-p:AgenticsAiKitVersion=<version>` instead, and the platform emulator runs from
its container image (also not yet tried).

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

Each example's platform listens on `http://localhost:77NN` (NN is the example number) in every
language, so any client works against any AppHost. Keys for 02, 03, 05 and 06 are Aspire parameters
marked secret (`openai-key`, `vercel-ai-gateway-key`, `scaleway-key`, `hetzner-key`): set them as
`Parameters__openai-key` in the environment, with `dotnet user-secrets set Parameters:openai-key …` (.NET
AppHosts only), or in the dashboard when Aspire asks. 07 in TypeScript and Go looks only at the environment
to decide whether a keyed upstream joins. The provider key reaches only the platform; clients only ever hold an
`aip_` platform key (§9.2).

The platform keeps its state (projects, keys, usage) under `.local/` in the example's directory. Delete it
for a clean start.

## Findings

What these examples taught about the spec is in [FINDINGS.md](FINDINGS.md).
