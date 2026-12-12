# Findings from the examples (phase 1: model routing)

What building and running [the examples](README.md) showed about ai-platform/1 Draft 2. Each entry
names the section, what happened, and a suggestion. "Emulator" means the Agentics platform emulator
the examples run; where it made a choice the spec leaves open, the entry says so.

## Spec

### F1. A developer can't sign in without a person (§7.1)

The device flow needs a person to approve the code, and §7.1 says a client MUST NOT start one when it
is not interactive. The smoke clients are exactly that: scripts that must run unattended against a
local platform. They pass only because the emulator offers an extension
(`/x/agentics/demo/device/approve`) that the spec does not know about. Every conformance harness and
every SDK test suite will need the same back door.

*Suggestion:* name a test-only approval hook in the spec (an OPTIONAL extension, advertised in
discovery, forbidden in production conformance), so harnesses are portable across platforms.

### F2. A model service's refusal has no code (§9.8)

When an upstream rejects the platform's own key (an expired provider key), or a model's upstream has no
key configured, the caller's `aip_` key is fine and the fault is the operator's. §9.8's table has no
code for it. Its last paragraph says upstream errors SHOULD be passed through. Passing a provider's 401
through makes the client believe its own key is invalid, and the provider's body may name the
provider's key. The emulator answers `502` with no `code`, in the native shape.

*Suggestion:* add `upstream_unavailable` (502/503, "the platform cannot reach or authenticate to the
model service; retry later or contact the operator"), and say that upstream 401/403 MUST NOT be passed
through as such.

### F3. Caller context goes to every upstream (§9.5, §18)

§9.5 says the platform sends `project`, `app`, `stage`, `developer` and the registration's context
upstream on every request. That is right for an upstream the operator runs (a Foundry account, a
replay platform). For a third-party API (OpenAI, a routing gateway) it hands the developer's username
and the project's name to someone else. The emulator does not send them to OpenAI-compatible upstreams
by default.

*Suggestion:* make forwarding conditional on the upstream's kind, or state in §18 that the operator
decides per upstream, and that a registration's `context` is not a channel to the provider.

### F4. A local platform cannot honestly state its data plane (§12.1, §12.4)

§12.4 says `dataBoundary.dataPlane` MUST state where the data plane runs and a registration's boundary
MUST contain it. A platform on a developer's machine runs in `local`, and `local` is within no geography
but `local` and `global`, so every `EU`-bounded registration against an honest local platform would be
unmeetable. The emulator sidesteps it by reporting the models' geographies as `dataPlane`, which is not
what §12.4 means.

*Suggestion:* say that a `local` data plane is within any boundary when the platform's conformance is
`local` or development, or let `dataPlane` be omitted for local platforms.

### F5. A routing gateway's geography is unknown, and `global` is overloaded (§12.1, §12.3)

A routing gateway (example 03) does not say where a request is processed. The only token that fits is
`global`, and `global` means two things: as a model's geography, "anywhere" (outside every country and
zone); as a boundary, "no restriction". A model in `global` is therefore granted only to a registration
whose boundary contains `global`, which is right, but the same word in `dataBoundary.max` (the
emulator's default is `["EU", "global"]`) makes `max` allow everything and §12.3 rule 1 a no-op.

*Suggestion:* separate the two meanings, for example `unknown` (or `undisclosed`) for a geography and
`global` for a boundary only.

### F6. Is a grant all or nothing? (§8.7)

Grant rule 1 says an unmeetable requirement is "a denial with a reason". It does not say whether the
denial is of that role or of the whole registration. The emulator denies the whole registration:
one model outside the boundary and nothing is granted. The smoke clients ask for one role per
catalogue model, so a single out-of-boundary model in a catalogue turns every client red.

*Suggestion:* state it. If whole-registration is intended, a client needs a way to ask only for what
can be granted (a `bestEffort` flag, or the catalogue marking what the project's boundary allows).

### F7. Projects are POST, apps are PUT (§8.5, §8.6)

An app is created idempotently with `PUT /projects/{p}/apps/{a}`. A project is created with
`POST /projects` and `409 conflict` when the id exists, without saying whether the caller is a member of
the existing one. A setup script must therefore treat `409` as "maybe fine" and then `GET` the project
to find out. It also tells any `develop` caller which project ids exist.

*Suggestion:* allow `PUT /projects/{p}` as create-if-missing for members, and answer `404` rather than
`409` to a caller who may not see the project.

### F8. Two list shapes for models on L2 and L3 (§8.3, §9.3)

`GET /api/v1/models` answers `{etag, models: [...]}`; `GET {openai}/models` answers the OpenAI list
`{object, data: [...]}`; `GET {anthropic}/v1/models` the Anthropic one. That is deliberate (§9.3 is
there so SDKs work), but the first version of a smoke client read `catalogue.data` and got nothing.
Worth a sentence in §8.3 that the catalogue is not an OpenAI list.

### F9. Discovery gives no endpoints for the built-in sign-in (§6, §7.1)

With `brokered: false` a client needs a second request (`{issuer}/.well-known/openid-configuration`) to
find the device and token endpoints; with `brokered: true` they are in discovery. Every client therefore
carries both paths. Not wrong, but a platform could always publish `deviceAuthorizationEndpoint` and
`tokenEndpoint` in `auth`, so a client needs only one.

### F10. `/v1` is in one base URL and not the other (§6, §9.1)

`inference.openai.baseUrl` ends in `/v1`; `inference.anthropic.baseUrl` does not, and the client
appends `/v1/messages`. That follows each SDK's convention and §9.1 shows it, but a client that builds
URLs by hand trips on it. A sentence in §6 next to the two fields would do.

### F11. Some catalogue members describe the implementation, not the model (§8.3, §10.3)

The kit's hosting verbs build one neutral catalog that any implementation can read: upstreams (id,
kind, base URL, the *name* of the key parameter) and routes (platform model → upstream + upstream
model, with family, geography, protocols, attestation). The emulator is one translation of it; a
proxy's `model_list` (`model_name` → `model`, `api_base`, `api_key`) is another, and the kit's tests
produce one. Most of §8.3 maps onto that cleanly. Three members do not:

- **`protocols`** (§8.3: "the model can be reached over"; §10.3: "natively, or through translation
  the platform explicitly offers"). Whether a model is reachable over `anthropic.messages` depends on
  the implementation, not on the declaration: a pass-through gateway can only offer what the upstream
  speaks, a translating one can offer more. A declaration shared by several implementations can only
  say what the upstream speaks natively, and each implementation has to compute the advertised set.
  Suggestion: say in §8.3 that `protocols` is the platform's offer, and that a platform MUST NOT list a
  protocol it neither passes through nor translates.
- **`geography` and `attestation` with more than one route.** One platform name may sensibly route
  to several deployments (fallback, load spreading). §8.3 gives a model one `geography` array and one
  `attestation`, and does not say how they combine. Suggestion: the union of the routes' geographies
  and the weakest attestation, stated in §8.3 or §12.2.
- **`pins`** ("Pinned names that currently resolve to the same upstream"). A pin exists to keep
  resolving to the old upstream model after the unpinned name moves (§10.2 step 2). At that moment it
  no longer resolves to the same upstream, so it drops out of `pins`, and it is not an `id` either: a
  name that still resolves becomes invisible in the catalogue. In a route table a pin is simply its own
  route. Suggestion: list pinned names as catalogue entries in their own right (with
  `deprecatedAfter`), and keep `pins` on the moving name as a hint.

`kinds` and `deprecatedAfter` have no hosting input in the kit yet (every model is `chat`), and tier
defaults (§10.2 step 4) are per tier in the spec but one map in the kit; both are kit gaps, not spec
problems.

## Hosting and tooling (not the spec, recorded so they are not mistaken for it)

- **Polyglot AppHosts work with a custom C# integration.** A TypeScript and a Go AppHost that list the
  kit's `.csproj` under `packages` in `aspire.config.json` get a generated SDK with the kit's verbs, and
  started the platform; all three smoke clients passed against both (01 and 07). Requirements found on
  the way: the verbs need `[AspireExport]`; an optional parameter before a `params` array generates
  TypeScript that does not compile, so the kit exports a second form of `Model` with both optional;
  synchronous callbacks need `RunSyncOnBackgroundThread = true`.
- **`aspire.config.json` takes no variables**, so a local kit path cannot be committed portably
  (`use-kit.sh` rewrites it). Referencing the kit through a symbolic link broke both the integration
  build and the emulator's build output.
- **`params` and optional arguments read differently per language**: C#
  `Model("x", "d", "f", ["SE"], "declared", "openai.chat")`, TypeScript
  `model("x", "d", "f", ["SE"], { protocols: [...] })`, Go
  `Model("x", "d", "f", []string{"SE"}, aspire.ModelProtocols{...})`.
- **Callbacks with only setters** (`RunAsEmulator`) become `await o.hostPort.set(7701)` in TypeScript and
  `o.SetHostPort(&port)` in Go.
- **The catalog is implementation-neutral.** `WithFakeLlm`, `WithOpenAI`, `WithHetzner` and the other
  verbs only fill `AIGatewayResource.Catalog` (plain, serialisable, key values never in it);
  `RunAsEmulator` translates it into the emulator's configuration at start. A Foundry upstream's
  address is known only at start, so its `baseUrl` is empty in the catalog and the emulator binding
  supplies it.
