# Findings from the examples

What building and running [the examples](README.md) showed about ai-platform/1 Draft 2. Each entry
names the section, what happened, and a suggestion. "Emulator" means the Agentics platform emulator
the examples run; where it made a choice the spec leaves open, the entry says so.

F1 to F11 are from phase 1 (plain model routing). F12 to F24 are from phase 2 (the thin platform); each
carries a verdict and an evidence grade, explained above F12.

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

## Spec, phase 2: the thin platform

F12 to F24 come from the thin-platform experiment: the same platform with its data plane switched between
`full` and `passthrough`, in front of six kinds of upstream. The measurements are in
[CONFORMANCE-MATRIX.md](CONFORMANCE-MATRIX.md) ("column 7" below is a column of that table), and what we
suggest doing about them is in [DRAFT-3-PROPOSALS.md](DRAFT-3-PROPOSALS.md).

Each entry was checked a second time against the spec text and the run output, and carries a verdict and
an evidence grade. Claims that did not survive that check are not listed here; the proposals file names
them under "Considered and not proposed".

- **CONFIRMED**: the text says it, or a run showed it. **PLAUSIBLE**: likely, but not run or not isolated.
- **(M)**: a cell of the matrix. **(S)**: a supplementary script or a unit test of the kit, not re-run with
  the matrix. **(A)**: the upstream was a stand-in we wrote, so only the platform's relaying is measured, not
  a real provider's shape. **(text)**: follows from reading the spec. **(none)**: reading of vendor
  documentation or source; nothing was run.

Real LiteLLM (columns 6 to 11) was the only real upstream when these findings were written. API Management
was run live afterwards (2026-12-13, column 19; F22), as were four providers (the live-run sections of the
matrix); findings written before those runs keep their original grade unless they say otherwise.

### F12. Who enforces a limit when the platform does not read the answer? (§9.7). CONFIRMED (M)

§9.7: "Limits are enforced per registration. When a limit is reached, the platform MUST answer
`429 token_limit_exceeded` with `Retry-After` (seconds)." Under passthrough the platform forwards bytes
and does not read usage from the answer. That fails in two different ways, in all nine passthrough columns:

- **One shared upstream key** (columns 3, 16, 18): with `tokensPerMinute: 1`, four calls all answered
  `200`. The limit is not enforced at all.
- **An upstream key per credential, carrying the same limits** (columns 4, 5, 7, 9, 11, 14): the upstream
  enforces it and the caller gets a `429` with `Retry-After`, but in the upstream's words: code `429` from
  LiteLLM (real), `rate_limit_exceeded` from the OpenAI stand-in (A), and no `{prefix}limit` header.

This is the only MUST of §9 that every passthrough column breaks. A third case sits beside it: an upstream
`429` that is about the *platform's* account with the provider, not about the registration, was relayed
unchanged in both modes (S, A). §9.7 covers registration limits, and §9.8's list of upstream errors
("4xx from the provider for a malformed body, 5xx, overload") does not clearly include it. The text does
not say which `429` a platform must rewrite. That overlaps F2.

*Suggestion:* say that the platform stays responsible when an upstream does the counting, and what the
caller must see in that case: at least the status, `Retry-After` and a protocol code. Give an upstream's
own throttling a code of its own so a client can tell "my budget" from "the provider is busy".

### F13. A request-rate limit has no name on the wire (§8.7, §9.7). CONFIRMED (text)

`requestedLimits` accepts `requestsPerMinute` (§8.7), but §9.7 names only `tokensPerMinute` or
`tokensPerMonth` as values of `{prefix}limit`, and the only code is `token_limit_exceeded`. A platform
that enforces the request rate has nothing defined to answer with. Related and only PLAUSIBLE (none): a
gateway that counts per gateway instance, or that answers a monthly quota with `403`, would need the same
sentence to say what the edge must turn it into.

*Suggestion:* add `requestsPerMinute` to the header's values and say that `token_limit_exceeded` is the
code for every registration limit, whatever it counts.

### F14. Under passthrough the response names the upstream model (§9.4, §10.1). CONFIRMED (M)

§9.4: "The response's `model` field SHOULD contain the value the caller sent." With an unparsed answer
the caller gets the upstream's name: `vendor/gw-chat` (columns 3, 4, 5), `anthropic/claude-fake-large`
(column 16), and from the OpenAI stand-in a dated snapshot, `gpt-5-mini-2025-08-07`, for a model
configured as `gpt-5-mini` (column 14; all A). That last one matters: "route by names identical to the
upstream's" does not close the gap against a provider that answers with a snapshot name.

It is a SHOULD, so nothing breaks. But §10.1's table says the upstream model is visible to "the
platform's own configuration only", and passthrough contradicts that. Real LiteLLM (columns 7, 9, 11)
is the mild case: the caller sent a role and got the platform-model name back, which is not an upstream
identifier. An alias per key in the proxy may close even that (S), so for that upstream it is an adapter
matter.

*Suggestion:* keep the SHOULD, say clients MUST NOT fail on a different value, and widen §10.1's
"visible to" for platforms that relay answers unparsed. A response header naming the platform model
would give such a platform a cheap way to say what was resolved.

### F15. "Upstream identifiers" is not defined, and only relayed errors are covered (§9.8). CONFIRMED (text; leaks M)

§9.8's last sentence is the only rule: upstream errors "SHOULD be passed through in the same native
shape, with credential and upstream identifiers removed." Error bodies are therefore already in scope.
What the text does not say:

- what an upstream identifier is. The only other use of the term (§8.3, `family`) means a model name.
  Whether a key hash, an organisation or project id, a request id or routing metadata counts is open;
- anything about response headers or about successful bodies.

What leaked in the runs, all in passthrough `429` bodies: the hash of the caller's key at LiteLLM
(M, real, columns 7, 9, 11) and the project and organisation id at the OpenAI stand-in (M, A, column 14).
In successful bodies, a hosted routing gateway's routing metadata passes through in both modes (S, A).
The probe's row D9.8-8 checks header names only and is the probe's own invention, so it passes
throughout. `anthropic-ratelimit-*` headers are not a leak: §9.7 permits them.

*Suggestion:* define the term with a list, and state the scope: relayed error bodies (already), response
headers (an allow-list is simplest), successful bodies (say they are relayed as the upstream wrote them).

### F16. A caller's key that is also the upstream's key (§9.2, §17). CONFIRMED (M, A; column 5 only)

The thinnest setup lets the platform key *be* the gateway's own key for that credential, so nothing is
rewritten on the way through. The key format allows it: `keyPrefix` may be null and the prefix is a
SHOULD (§8.8). But three passages forbid it, not one:

- §9.2: "The platform MUST strip every credential header before calling an upstream."
- §17, key handling: "All credential headers are stripped before the upstream call."
- §17, upstream credentials: "Credential headers never reach an upstream; the platform authenticates
  to upstreams with credentials of its own."

D9.2-4 fails in column 5 by construction. This mode was not run against real LiteLLM.

A consequence, from a unit test of the kit (S): the platform "MUST store only a hash" (§8.8), so when the
gateway loses a caller key the platform cannot put it back; the key has to be minted again.

*Suggestion:* decide it. Either caller keys are outside the protocol, or the spec says when a gateway the
operator runs counts as part of the platform (and so is not "an upstream"). The second reading also
covers an organisation's gateway standing at the platform's origin (F22).

### F17. §9.5 has no requirement keyword (§9.5, §18). CONFIRMED (text); extends F3

F3 already says caller context should not go to every upstream. Reading §9.5 again for the probe: "For
each request, the platform sends upstream (and to replay platforms) a set of caller-context headers".
There is no MUST or SHOULD in that sentence, in §8.7's "sent upstream", or in §16.4. The probe's rows
D9.5-1 and D9.5-2 call it a MUST, and that is the probe's reading. They fail in columns 12 to 18, in
full mode as well as passthrough, because the kit does not send context to an upstream a third party runs.

Through LiteLLM the rows are N-A: the provider is two hops away and the probe's marker did not cross the
proxy. Whether the context reaches the provider through a proxy is PLAUSIBLE only; the proxy's own
header-forwarding setting was not tried. On a literal reading the proxy is the upstream, and it did
receive the headers.

*Suggestion:* give the sentence a keyword and a condition in one go: MUST to an upstream the operator
runs and to replay platforms; not by default to anyone else.

### F18. Two `model` members in one request (§9.4). CONFIRMED (S; text silent)

JSON allows a member name twice and parsers disagree on which one wins. A platform that reads `model`
to check the grant and then forwards the original bytes can approve one value while the upstream acts on
the other. §9.4 does not mention it. The kit rejects such a request under passthrough (two unit tests);
that is the kit's choice, not the spec's.

*Suggestion:* one sentence in §9.4: reject a request with more than one top-level `model`, or forward
only what was judged.

### F19. Usage cannot say that it is incomplete (§14.1, §14.2). PLAUSIBLE (S)

Under passthrough with one shared key the platform attributes every request (the §14.1 MUST holds) but
has no token counts for them; with a key per credential the counts can be fetched afterwards from the
upstream's own usage report, so they lag. §14.2's row has `requests`, `inputTokens`, `outputTokens` and nothing that says "these
tokens are not all in yet" or "these requests were not metered". A reader of the report cannot tell a
cheap month from a blind one. Evidence is a unit test and ledger figures from an earlier run; the ledger
was not read again when the matrix was made.

*Suggestion:* an optional per-row count of requests whose tokens are missing, and a top-level timestamp
up to which the figures are complete.

### F20. Translated Messages: is an estimate a count, and do the version headers survive? (§9.1, §10.3). PLAUSIBLE; extends F11

F11 and Appendix A issue 9 already cover that a platform has no way to advertise translation. Two things
are new:

- With LiteLLM translating Messages for a provider that only speaks the OpenAI API, `count_tokens`
  answered `404` (D9.1-2, columns 8, 9, 11; M, but the missing path is in our stand-in provider, so this
  shows the dependency and not a defect of the proxy; column 8 is full mode). Whether a local *estimate*
  would satisfy §9.1's "MUST serve … `count_tokens`" is not stated.
- A supplementary run found that `anthropic-version` and `anthropic-beta` did not reach the provider
  through translation (S). §9.1 says they MUST pass through unchanged. The matrix does not confirm it:
  D9.1-3 is N-A in every LiteLLM column.

*Suggestion:* when translation gets its marker, say with it that the version headers apply to the hop
that speaks Messages, and whether `count_tokens` may be an estimate (and how the caller is told).

### F21. A registration cannot be removed (§8). CONFIRMED (text); the need is PLAUSIBLE

§8 can revoke a credential, remove a workload binding and suspend a registration. It has no call that
deletes a registration, an app or a project. With a key, a project or a subscription per registration at
the upstream, there is then no protocol event on which to clean those up; at one provider (per its
documentation, not run) projects can only be archived.

*Suggestion:* `DELETE` on a stage's registration, defined as revoking every credential and binding and
keeping the usage.

### F22. An organisation's own gateway as the platform origin. CONFIRMED (M, live; column 19)

*Update 2026-12-13: run live* (topology c, [09-foundry-apim](dotnet/09-foundry-apim)): MUST 19 pass / 2 fail /
11 N-A, SHOULD 3 pass / 2 fail. The paper predictions held: one key header per API (stricter than predicted:
`api-key` did not work either), the dated-snapshot `model`, and the token-limit `429` mapping, which passed.
Still not tested: `Authorization` precedence (D9.2-2 passed vacuously) and the monthly-quota `403`. New keys
took 2 to 15 s to become usable and revoked keys were refused after 2 to 8.3 s. Draft 3 §4.7, §6.3, §8.8.1,
§9.4 and §9.7 take these in (§9.2 is unchanged: the one-header limit is a stated caveat of topology c, and
D9.2-1 stays a failure there). The paper assessment below is kept as written before the run.

§5.2 lets any component stand at the origin as long as the paths are served there, so an API gateway the
organisation already runs could route `/api/v1` to a small control plane and `/openai` and `/anthropic`
straight to the model service. We wrote policy files for that with Azure API Management in front of
Foundry and assessed them against the probe's rows on paper. None of it was loaded into a gateway. From
vendor documentation, the rows that would not pass as written:

- **§9.2 key headers.** The gateway takes one key header name per API, where `credentials.keyHeaders` is
  one list for the whole platform. And it reads its own key header before `Authorization`, the opposite
  of §9.2's MUST.
- **§9.7.** Its monthly token quota answers `403`, and its counters are per gateway instance where §9.7
  says "per registration" (see F13).
- **§8.10.** The 10 seconds bind "the platform", which is right. But here no code of ours stands at the
  edge to refuse first, and the gateway's own propagation time for a suspended key is not documented.
- **§9.4.** The response's `model` cannot be rewritten without buffering the body (F14).

*Suggestion:* none yet. Run it before changing the text. The conformance suite (§16.4) should measure
the edge, whoever stands there.

### F23. A grant's `limits` may promise more than the upstream can hold (§8.7). PLAUSIBLE (S and none)

The grant's `limits` are "What is enforced". Two cases where a per-credential upstream key cannot carry
them: a gateway that budgets in currency has no monthly *token* quota (measured only as: the currency
budget answers `422`, or `429` when configured, without `Retry-After`; S), and a provider whose
organisation-wide cap is lower than the granted limit (documentation reading; the kit logs it and mints
the key anyway). In both the grant states a limit nobody enforces unless the platform also counts.

*Suggestion:* a reason code next to `limits.capped` for "enforced by the platform only" or "capped by the
model service", so the grant stays truthful.

### F24. Per-credential upstream keys have to be kept somewhere (§8.8, §17). PLAUSIBLE (text)

§8.8's "MUST store only a hash" is about the platform key. When the upstream chooses the value of its
own key (a provider's service-account key), the platform must keep that value readable to use it. §17
already says the platform "necessarily holds every provider secret", so nothing is contradicted; the
number of such secrets just grows from one per upstream to one per credential.

*Suggestion:* an informative note in §17: derive per-credential upstream keys where the upstream lets
the caller choose the value, hold them encrypted where it does not, and revoke them with the platform
credential.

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

### From the thin-platform experiment

- **The probe is not the conformance suite.** Its Level column is our reading: D9.5-1 to D9.5-3 are
  marked MUST where §9.5 has no keyword (F17), and D9.8-8 is a row of our own with a deny-list of header
  names. D9.8-6 (`boundary_violation`, `registration_pending`, `stage_mismatch`) is N-A in all 18 columns
  that ran: it needs a second stage, an approval policy and a boundary the catalogue cannot serve.
- **Passthrough exists only for OpenAI-compatible upstreams** in the kit, so the scripted in-process model
  has no passthrough column.
- **`WithOpenAI` and `WithVercelAIGateway` hard-code the real host.** Their stand-in columns were run
  through `WithOpenAICompatible` at a local address.
- **The key prefix is configuration in the emulator, but the hosting verbs do not expose it.** LiteLLM
  wants its keys to begin with `sk-`; the spec leaves `keyPrefix` to the platform, so this is a kit gap.
- **The emulator accepts a catalogue that claims Messages for a model whose upstream only speaks the
  OpenAI API**, and a grant can require a protocol the data plane has no route for (`openai.embeddings`).
  Both are missing validation in the kit. An unlisted protocol answering `404` is conformant.
- **Importing a catalogue from a proxy that already runs** (`WithLiteLlmCatalog`): of five hand-written
  entries, one was imported and four were skipped by name: a wildcard (the proxy lists it as 230 names),
  a model with no geography, an embedding model, and a name that is not a valid platform-model id (§5.4).
  The id rule did its job. What an import needs is a convention for where geography and family live in the
  proxy's own model metadata; the kit reads `model_info.aip_geography` and `aip_family`. That is kit
  documentation, not spec.
- **An empty model list on a LiteLLM key means every model.** The adapter must never mint a key with an
  empty list for a registration that was granted nothing.
- **Blocking or deleting a key took effect within 45 to 81 ms** on a single LiteLLM instance (worst of
  five rounds each; S). With
  several instances the proxy's own cache may hold a key longer (source reading, not run); the platform
  refuses first in every column, so D9.8-5 passes in all 18.
