# Proposals for Draft 3, from the thin-platform experiment

The question behind the experiment: an organisation already runs a model gateway or buys from a provider.
How little of an ai-platform/1 platform has to stand in the request path, and what in
[Draft 2](../draft/ai-platform-1.md) gets in the way of a thin setup?

> **Status, 2026-12-14: Draft 3 is written.** Every proposal below has been decided; the table says
> where each one landed in [Draft 3](../draft/ai-platform-1.md). The text below is kept as the record of
> what was proposed and why. Draft 3 also took in lessons from the live runs against four providers and API
> Management that came after this file was written; `CHANGELOG.md` lists them. A four-lens review of the
> Draft 3 text (coverage, implementability, an outsider's reading, security) then narrowed several of these
> dispositions; the table shows the result after that review.
>
> | Proposal | Disposition | Draft 3 |
> | --- | --- | --- |
> | P1 limits when an upstream counts | **Adopted, changed.** Limits are counted per `(project, app, stage)` by a platform component only; an upstream credential's own cap is a mirror or backstop, never the enforcement, and the overshoot must be bounded (a platform that learns usage late leaves token limits out); `requestsPerMinute` gets a `{prefix}limit` value; an upstream's own `429` is `upstream_rate_limited`; an exhausted operator budget, classified by meaning (`402`, a `429` or `403` naming a quota, `422`), is a new `503 upstream_budget_exhausted`; grant limits must be enforced or left out (`limits.unsupported`), plus `limits.platform-only` and `limits.upstream-shared` | §8.7 rule 6, §9.7, §9.8, §9.11, §19.7 |
> | P2 what counts as an upstream | **Adopted, changed.** Defined through *platform component* (configured by the platform's control plane and refusing on platform state; neither holding a limit nor being a processor under a DPA makes a service one) and *upstream* (an operator-run model service stays an upstream); a platform key MUST NOT reach an upstream (rather than "a party other than the operator"); native upstream keys are never handed to clients | §2.3, §5.2, §9.2, §17 |
> | P3 upstream identifiers | **Adopted, changed.** Definition widened (masked key, API base, generation id, billing members); removal is MUST in error bodies and SHOULD in successful bodies and streams (P3 left successful bodies as written); response headers follow an allow-list; upstream `401`/`403` are `502 upstream_unavailable`, a model the upstream does not serve is `502 model_unavailable`; signed fields are an exception | §9.6, §9.11, §9.8 |
> | P4 caller context keyword and condition | **Adopted, changed.** Sent to replay platforms and platform components; to any other upstream only by explicit per-upstream configuration (a DPA is not that), and `developer` never; `user` and `connector` reserved on every surface | §9.5, §8.7, §18 |
> | P5 response `model` | **Adopted** as proposed; `{prefix}model` registered | §9.4, §10.1, §19.18 |
> | P6 duplicate `model` | **Adopted**, with the code `invalid_request`, on every data plane; any other platform-owned member named twice is the same | §9.4, §9.10, §19.3 |
> | P7 usage completeness | **Adopted**: `completeThrough` (SHOULD), `unmeteredRequests` (MUST when not 0) | §14.2 |
> | P8 translation | **Adopted, changed.** `translated` as proposed; `count_tokens` estimate marked with `{prefix}token-count: estimate`; closes Appendix A issue 9 | §8.3, §9.1, §10.3 |
> | P9 removing a registration | **Adopted, changed.** RECOMMENDED, outside the `platform` MUST list, advertised by `controlPlane.registrationDelete`; `405` with `Allow` where not offered; releases upstream objects; a recreated registration continues the period's consumption | §6.3, §8.21, §16.2 |
> | P10 per-credential upstream keys | **Adopted, strengthened**: derived or encrypted (MUST; one logged exception for an API-management origin whose keys are retrievable), refused first and deleted within 10 s of revocation (SHOULD) and by the next reconciliation (MUST); `readyAt` before first use; a live-key cap answering `429 too_many_credentials` (SHOULD) | §8.8.1, §8.9, §8.10, §17 |
> | P10 suite | **Adopted**: measure at the origin, provoke every code, pace, inspecting fixture upstream; rows listed | §16.4, Appendix C |
> | P10 `inference.anthropic` echo | **Adopted, strengthened**: present if and only if a model lists `anthropic.messages` (MUST); the grant echo lists only surfaces a granted role speaks | §6.3, §8.7 |
> | §4 considered and not proposed | **Kept** as an appendix; the failed-mint item is now a requirement (§8.8.1) | Appendix D |
> | §2 (c) API Management as origin | **Run live since** (2026-12-13): MUST 19 pass / 2 fail / 11 N-A, SHOULD 3 pass / 2 fail; see FINDINGS F22 | §4.7 |

This file is a proposal, not part of the specification. Every "proposed text" below is a draft for
discussion. The evidence is in [FINDINGS.md](FINDINGS.md) (F12 to F24) and
[CONFORMANCE-MATRIX.md](CONFORMANCE-MATRIX.md); "column 7" means a column of that matrix. The evidence
grades are the ones FINDINGS.md uses: (M) a matrix cell, (S) a supplementary script or unit test, (A) the
upstream was a stand-in we wrote, (text) reading of the spec, (none) nothing was run.

What was and was not run, in one place:

- **Run:** the kit's probe (32 MUST and 5 SHOULD rows of §9) in 18 setups. The real LiteLLM proxy
  container with a stand-in provider behind it; local stand-ins for everything else.
- **Not run:** any real provider or paid service. Azure API Management in any form (design, policy files
  and unit tests against a stand-in for its management API only). Caller keys against real LiteLLM.
  TypeScript and Go. `boundary_violation`, `registration_pending` and `stage_mismatch` on the data plane.

## 1. The answer in short

A platform that only checks the key, the grant and the kill switch and then forwards the bytes
(`passthrough`) passes almost all of §9. In all nine passthrough columns it breaks exactly one MUST that
is specific to passthrough: §9.7's `429 token_limit_exceeded`. It also misses two SHOULDs (the response's
`model`, the `{prefix}limit` header). Everything else that fails in those columns also fails in full mode,
is a choice of the kit, or follows by construction from caller keys (D9.2-4 in column 5, proposal 2).

Read "passes" with the matrix's limits in mind: the probe covers §9 only, it is not the conformance suite
of §16.4, and a row it could not judge in a setup is N-A, not a pass.

So Draft 2 already permits a thin platform in everything but limits. Draft 3 needs one real decision
(§9.7), one clarification of what "an upstream" is (§9.2, §17), and a handful of sentences.

## 2. Deployment topologies under the same-origin rule

§5.2 requires the control plane and the data-plane bases to be same-origin with the platform URL, and
§6.4 rule 3 makes a client refuse a discovery document that says otherwise. It does not say *what* must
stand at that origin. Three arrangements satisfy it. They are not equally well supported by evidence.

```
(a) full front               (b) thin passthrough            (c) the organisation's gateway is the origin

 client                       client                          client
   │ aip_ key                   │ aip_ key                      │ key = the gateway's own key
   ▼                            ▼                               ▼
 platform  parse, resolve,    platform  check key, grant,     API gateway ── /api/v1, /.well-known ──▶ control plane
   │       meter, rewrite       │       kill switch; forward    │  (policies written by the control plane)
   │ one key of its own         │ the credential's own          │ /openai, /anthropic
   ▼                            ▼ upstream key (mirrored)       ▼
 gateway or provider          gateway or provider             model service
```

### (a) Full front: measured, no failing row

The platform parses each request, resolves the model, counts tokens and writes its own errors. The
upstream sees one key, or one per credential. Columns 2, 6 and 10 have no failing row among those the probe
could judge: column 2 (a stand-in gateway) with 1 of 32 MUST rows N-A, columns 6 and 10 (real LiteLLM) with
10 of 32 N-A each. The columns with a third-party provider behind the platform (12, 13, 15, 17) fail only
D9.5-1 and D9.5-2, which is proposal 4. One full-mode column fails a MUST: column 8, where the proxy
translates Messages and `count_tokens` answers `404` (proposal 8). D9.8-6 is judged in no column.

That is the strongest result of the three, and it is still not a proof of conformance: §9 only, and
stand-ins everywhere except the proxy.

Cost: the platform is in the hot path for every byte, and it is one more place that must understand
every request shape the upstream accepts.

### (b) Thin passthrough with mirrored upstream keys: measured, one MUST short

The control plane creates a key at the upstream for every platform credential, with the same model scope
and the same limits, and suspends and deletes it with the credential. On the data plane the platform
checks the caller's key, the grant and the registration's state from memory, swaps the key for its twin,
and forwards the body unparsed (it reads `model`, nothing else).

Measured in columns 4 (stand-in), 7, 9, 11 (real LiteLLM) and 14 (OpenAI stand-in). The upstream enforces
the limits, but answers in its own words, so D9.7-1 fails: a MUST. D9.4-4, D9.4-5 and D9.7-3 (SHOULD)
fail with it. The kill switch and revocation pass (D9.8-4, D9.8-5), because the platform refuses first.

**Under Draft 2 this topology satisfies same-origin but is not conformant** until either proposal 1 is
adopted or the platform rewrites an upstream `429` (a change by status code alone; not built, not run).

Without mirrored keys (one shared upstream key, columns 3, 16, 18) the limit is not enforced by anyone.
That is not a spec problem: a platform that keeps the limit to itself has to count.

A sub-case is `caller` keys: the platform key *is* the upstream gateway's own key, so not even the key is
swapped. Column 5 only, against a stand-in. It contradicts §9.2 and §17 as written (proposal 2).

### (c) The organisation's existing gateway as the origin: designed, NOT RUN

*Update 2026-12-13: since run live (column 19 of the matrix; FINDINGS F22, now CONFIRMED). The paragraphs
below are the record from before the run. Draft 3 keeps topology (c) with stated caveats (§4.7) and one
logged exception to the hash rule for its retrievable keys (§8.8.1, Appendix A issue 40).*

An API gateway the organisation already operates is the platform origin. It routes `/.well-known` and
`/api/v1` to a small control plane and sends `/openai` and `/anthropic` straight to the model service.
The control plane writes the gateway's configuration: a subscription key per credential, a product per
registration, and policies for the model check, the token limits, the error shapes and the response
headers. No code of the platform's is in the request path.

We wrote this for Azure API Management in front of Foundry: policy files, a provider that writes through
the management API, and unit tests against a stand-in for that API. **Nothing was loaded into a gateway
and no probe ran** (columns 19 and 20). An assessment on paper against the probe's rows, from vendor
documentation read on 2026-12-12, expects these to fail as written: one key header name per API and the
gateway's own header read before `Authorization` (§9.2), a monthly quota answered with `403` (§9.7), and
the response's `model` (§9.4). See F22.

Same-origin permits this. Whether it conforms is unknown until it is run. Treat it as the migration
target worth testing next, not as a result.

### What the three have in common

In all three the client sees one origin and one key, and the control plane is the same small service.
What moves is who does the per-request work. The less the platform does there, the more the remaining
§9 requirements have to be met by configuration the control plane writes into someone else's product.
Proposals 1 to 3 are what makes that possible without lowering what the caller can rely on.

## 3. Proposals, in priority order

### P1. Limits when an upstream does the counting (§9.7, §9.8, §8.7)

**Problem.** §9.7 says the platform MUST answer `429 token_limit_exceeded`. A platform that forwards
answers unread cannot count tokens, and an upstream that counts for it answers with its own code. It is
the only MUST that topology (b) breaks, and nothing says whether delegation is allowed at all. Three
smaller holes sit in the same paragraph: `requestsPerMinute` can be requested but has no `{prefix}limit`
value (F13); nothing says which upstream `429` the platform must rewrite, as opposed to the provider
throttling the platform's own account (F12, F2); and a grant's `limits` are "What is enforced" even when
the upstream cannot hold them (F23).

**Evidence.** D9.7-1 FAIL in all nine passthrough columns: never enforced in 3, 16, 18; enforced in the
upstream's shape in 4, 5, 7, 9, 11, 14 (M; 7, 9, 11 real, the rest A). D9.7-3 FAIL in the same six.
D9.7-2 (`Retry-After`) passes wherever a `429` occurred. F12, F13, F23.

**Proposed text**, replacing the first paragraph of §9.7:

> Limits are enforced per registration. The platform is responsible for enforcement. It MAY delegate the
> counting to an upstream that holds a credential of its own for the registration or for each of its
> credentials, configured with the grant's limits; a platform that forwards to an upstream without such a
> credential MUST count itself. A limit MAY be enforced on the request after the one that crossed it.
>
> When a limit of the registration is reached, the caller MUST receive status `429` with `Retry-After`
> (seconds), in the surface's native error shape with the code `token_limit_exceeded`, whichever component
> detected it. `token_limit_exceeded` is the code for every limit of the registration, including
> `requestsPerMinute`. The platform SHOULD also send `{prefix}limit` naming the limit that was hit
> (`tokensPerMinute`, `tokensPerMonth` or `requestsPerMinute`). For a monthly quota, `Retry-After` is the
> number of seconds until the period resets.
>
> A `429` from an upstream is the registration's limit when the upstream credential it answers for carries
> the registration's limits; the platform MAY treat every `429` on such a credential as that. Any other
> upstream `429` means the model service is throttling the platform. The platform MUST answer it with
> status `429`, the upstream's `Retry-After` when there is one, and the code `upstream_rate_limited`.

And in §9.8's table: `upstream_rate_limited`, 429, `rate_limit_error` on both surfaces, "The model service
is throttling the platform, not this registration (§9.7)". In §19.7: a reason code `limits.platform-only`
("this limit is not held by the model service; the platform counts it") so a grant stays truthful.

The overshoot sentence writes down what counting from the answer implies; in column 4 the `429` came on
the second call at one token per minute. It is a design choice, not a measured need.

The consequence for a thin platform: it must replace the body of an upstream `429`. It can do that on
the status code alone, without parsing requests or successful answers.

**Impact on existing clients.** A client that follows §9.8 ("rely on the HTTP status and the protocol
`code`") keeps working: the status is unchanged and `token_limit_exceeded` keeps its meaning. Two changes
are visible. A client that treats every `429` as its own budget will now sometimes see
`upstream_rate_limited`; it should retry after `Retry-After` and not report an exhausted quota. And
`{prefix}limit` may carry a third value. No discovery member changes.

**Alternative considered.** Allow the upstream's `429` shape under passthrough and require only the
status and `Retry-After`. Cheaper for the platform, but a client could no longer tell the three cases
apart, and upstream identifiers would keep leaking in exactly these bodies (P3).

### P2. What counts as "an upstream" (§9.2, §17, §5.2)

**Problem.** Three passages say that no credential header reaches an upstream and that the platform
authenticates upstream with credentials of its own. A setup where the platform key is also the key of
the organisation's own gateway contradicts all three, and so, read strictly, does topology (c), where
the caller's key is the gateway's subscription key and the gateway *is* the edge. The spec never says
whether a gateway the operator runs is "an upstream" or part of the platform.

**Evidence.** D9.2-4 FAIL in column 5 by construction (M, A). Not run against real LiteLLM. The three
passages and the lost-key consequence are in F16; topology (c) is F22 (run live since; CONFIRMED).

**Proposed text**, a new paragraph at the end of §5.2:

> A component that stands at the platform origin, or that the platform operator runs behind it and that
> authenticates callers with the platform's own keys, is part of the platform. Sections 8.10, 9 and 17
> apply to what the caller observes at the origin, whichever component produces it. An **upstream** is a
> model service beyond that: it does not recognise platform keys and is called with a credential the
> platform holds for it.

and in §9.2, replacing the last sentence of the paragraph on credential headers:

> The platform MUST strip every credential header before calling an upstream (§5.2). A platform key MUST
> NOT be sent to a party other than the platform operator.

§17's two sentences then stand unchanged. Add to §17, key handling: "A component that is part of the
platform and stores platform keys MUST store only a hash (§8.8). When such a component loses a key, the
key cannot be restored from the control plane and has to be minted again."

**Impact on existing clients.** None on the wire. For operators it draws a line that Draft 2 leaves to
interpretation: the organisation's own gateway may see the caller's key, a provider may not.

**Alternative considered.** Keep the strict reading and declare caller keys outside the protocol. That is
simpler and loses nothing measured, but it also rules out topology (c), where the edge component
necessarily sees the key the caller sends.

### P3. Define "upstream identifier" and what it is removed from (§9.8)

**Problem.** §9.8 asks for "credential and upstream identifiers removed" from relayed errors and defines
neither the term nor the scope beyond errors. In the runs a key hash, a project id and an organisation
id reached the caller in passthrough `429` bodies.

**Evidence.** D9.7-1 details in columns 7, 9, 11 (key hash; M, real) and 14 (project and organisation id;
M, A). Routing metadata in successful bodies of a hosted routing gateway, both modes (S, A). D9.8-8
passes everywhere because it checks header names only. F15.

**Proposed text**, replacing the last paragraph of §9.8:

> Upstream errors (4xx from the provider for a malformed body, 5xx, overload) SHOULD be passed through in
> the same native shape, with credential and upstream identifiers removed. An **upstream identifier** is a
> value that names something on the model service's side: an upstream model or deployment name, an
> account, organisation, project or key id, the hash of a key, a request id, or the name of a provider or
> route. A platform that does not parse upstream bodies MUST at least replace the body of every upstream
> `401`, `403` and `429` with an error of its own (§9.7, and `upstream_unavailable` below).
>
> Of an upstream's response headers the platform SHOULD forward only the content headers, `Retry-After`,
> and the rate-limit headers §9.7 permits. Successful bodies are relayed as the upstream wrote them and
> MAY contain upstream identifiers; see §9.4 for `model`.

This takes F2's suggestion with it: `upstream_unavailable` (502 or 503) when the model service refuses
the platform's own credential, and an upstream `401` or `403` never passed through as such. A
supplementary run showed the kit already answering `502` for an upstream `403`, while an upstream `402`
passed through (S, A).

**Impact on existing clients.** None for clients that follow §9.8. A client that parsed provider-specific
detail out of an error message loses it for `401`, `403` and `429`. With P1 in place every identifier
measured in an *error* body is gone, because all of those were in `429` bodies. The routing metadata in
successful bodies and the upstream model name (P5) stay.

### P4. Give §9.5 a keyword and a condition (§9.5, §8.7, §18)

**Problem.** "The platform sends upstream … caller-context headers" has no requirement keyword, and it
makes no difference between an upstream the operator runs and a third party's API. F3 raised the second
half. The first half means two implementations can both claim to conform while doing opposite things.

**Evidence.** D9.5-1 and D9.5-2 FAIL in columns 12 to 18, in full mode and passthrough alike, by a
default of the kit (M, A); PASS in columns 2 to 5 where the stand-in gateway was configured as the
operator's own. N-A through LiteLLM. F3, F17.

**Proposed text**, replacing the first sentence of §9.5:

> For each request, the platform MUST send a set of caller-context headers named
> `{callerContext.headerPrefix}{key}` to replay platforms and to every upstream that the platform operator
> runs or that processes data on the operator's behalf. It MUST NOT send the reserved key `developer`, and
> SHOULD NOT send the others, to any other upstream unless the operator has configured it to.

and in §8.7, for `context`: "sent to upstreams as §9.5 describes; it is not a channel to a third-party
provider."

**Impact on existing clients.** None; clients do not see these headers. Replay platforms keep what they
rely on. An application that put data in `context` expecting a third-party provider to receive it would
stop being served; we know of none.

### P5. The response's `model` when the answer is relayed unread (§9.4, §10.1)

**Problem.** The SHOULD cannot be met without parsing every answer, and with streaming every chunk. The
caller then sees an upstream name that §10.1 says only the platform's configuration can see.

**Evidence.** D9.4-4 and D9.4-5 FAIL in columns 3, 4, 5, 14, 16 with an upstream name (M, A) and in 7, 9,
11 with the platform-model name where a role was sent (M, real). Column 14 returns a dated snapshot name,
so naming platform models after upstream models does not help. F14.

**Proposed text**, replacing the last sentence of §9.4:

> The response's `model` field SHOULD contain the value the caller sent. A platform that relays the answer
> without parsing it MAY leave the upstream's value in place; it SHOULD then send `{prefix}model` with the
> resolved platform model as a response header. Clients MUST NOT treat a different `model` value as an
> error.

and in §10.1's table, "Visible to" for the upstream model: "the platform's own configuration; and the
`model` field of answers a platform relays unparsed (§9.4)".

**Impact on existing clients.** A client or SDK that compares the response's `model` with what it sent
was already only protected by a SHOULD; the new MUST NOT makes the expectation explicit. `{prefix}model`
is a new, optional response header.

### P6. More than one `model` member (§9.4)

**Problem.** A platform that judges `model` and forwards the original bytes can approve one value while
the upstream acts on another, when a body carries the member twice.

**Evidence.** Two unit tests of the kit, which rejects such a body under passthrough (S). The spec is
silent. F18.

**Proposed text**, added to §9.4:

> A request body whose top-level object has more than one `model` member MUST be rejected with status
> `400` in the surface's native shape, unless the platform forwards a body in which only the member it
> judged remains.

**Impact on existing clients.** None for any client that writes JSON with a library.

### P7. Usage that knows it is incomplete (§14.1, §14.2)

**Problem.** With a thin data plane, tokens are either unknown to the platform or fetched later from the
upstream's own report. §14.2 has no way to say so, and a report with missing tokens looks like a cheap
period.

**Evidence.** A unit test (requests attributed, tokens absent under passthrough) and ledger figures from
an earlier run of the experiment; not read again when the matrix was made (S). No MUST of §14 is broken:
requests are attributed. F19.

**Proposed text**, added to §14.2's response:

> `completeThrough` (timestamp, OPTIONAL): the platform has all token counts for requests before this
> instant. A row MAY carry `unmeteredRequests` (integer): the number of requests counted in `requests`
> whose tokens are not included. A platform that cannot meter every request MUST send it when it is not 0.

**Impact on existing clients.** Additive; a client ignores unknown members (§5.3).

### P8. Translation: the marker, the version headers, `count_tokens` (§8.3, §9.1, §10.3, Appendix A issue 9)

**Problem.** F11 and issue 9 already record that a platform cannot advertise translation. The experiment
adds that a translating gateway is the normal case, not the exception, and two questions the marker has
to answer: do `anthropic-version` and `anthropic-beta` have to reach a provider that does not speak
Messages, and may `count_tokens` be an estimate?

**Evidence.** D9.1-2 FAIL in columns 8, 9, 11: `count_tokens` answered `404` (M; the gap is in our
stand-in provider, and column 8 is full mode, so it is not about passthrough). The version headers not
arriving through translation is from a supplementary run (S); D9.1-3 is N-A in all LiteLLM columns. F20.

**Proposed text.** In §8.3, a model member `translated` (array of protocol identifiers, OPTIONAL): "the
protocols in `protocols` that the model is reached over through translation by the platform or a
component of it". In §10.3: "A platform MUST NOT translate a protocol for a model unless the catalogue
lists it in `translated`." In §9.1: "The platform MUST pass `anthropic-version` and `anthropic-beta`
through unchanged to every hop that speaks the Messages API. For a model listed as translated,
`count_tokens` MAY answer an estimate."

**Impact on existing clients.** Additive. A client that wants native Messages only can check
`translated`; today it cannot know.

### P9. Removing a registration (§8)

**Problem.** Credentials can be revoked and a registration suspended, but nothing deletes a
registration. A platform that keeps a key, a project or a subscription per registration at the upstream
has no protocol event to clean up on.

**Evidence.** Reading of §8's table (text). The need shows in the OpenAI adapter, where a project is
created per registration (stand-in only). F21.

**Proposed text**, a new row in §8's table and a short section:

> `DELETE /projects/{p}/apps/{a}/stages/{s}` (owner, admin). Revokes every credential and removes every
> workload binding of the registration, then removes the registration. Usage already recorded is kept.
> A later `PUT` of the same stage creates a new registration.

**Impact on existing clients.** Additive.

### P10. Smaller notes

- **§17, per-credential upstream keys** (F24, text): "Where the platform keeps a credential at an
  upstream for each of its own, it SHOULD derive the value when the upstream lets the caller choose it,
  hold it encrypted when it does not, and MUST revoke it when the platform credential is revoked."
- **§16.4:** the suite measures the kill switch and revocation at the platform origin, on L3, whoever
  stands there. It also needs a second stage, an approval policy and an unservable boundary, or three of
  §9.8's codes are never tested; our probe has none of them.
- **§6.3:** `inference.anthropic.baseUrl` is required at all levels as an "echo", also on a platform that
  lists no model for `anthropic.messages`. Say that `models.protocols` is what a client goes by.

## 4. Considered and not proposed

These came up in the experiment and did not survive a second reading of the text.

| Claim | Why not |
| --- | --- |
| Extend §9.8 from headers to error bodies | §9.8's sentence is about relayed errors; bodies are already in scope. The gap is the definition and the other two scopes (P3) |
| State that the 10-second bound (§8.10) applies to the whole deployment | It already binds "the platform", unconditionally. Suspended and revoked keys were refused in time in all 18 columns |
| Allow a mint to fail with `502` when the upstream key cannot be created | Nothing forbids a failed mint. The kit chose never to fail it |
| Say something about exchanged keys (§7.4) and upstream keys | An exchanged key is "an ordinary L3 key"; nothing to add. Not tested |
| Let the platform choose the key value for the upstream's sake | Already allowed: `keyPrefix` may be null and the prefix is a SHOULD |
| Require paging on the model lists | Only `limit` is a MUST (§9.3) |
| Route by names identical to the upstream's, to fix the response `model` | A provider that answers with a dated snapshot name defeats it (column 14) |
| Require the geography header on errors | §9.6 requires it on success and leaves errors open; no conflict |
| Require the cached-token split in usage | §14.1 says "where the upstream reports it" |
| A metadata convention for imported catalogues | Useful, but it belongs with the adapter. §5.4's id rule did its job |
| One data plane per business unit by path | §5.2: "by credential, not by path". A choice, not an omission |

**Relaxing the same-origin rule itself** (§5.2, §6.4) was not tested and is not proposed. It would let a
client call a provider or gateway directly, with the platform as control plane only. It would also move
every requirement of §9 to a party that does not know the protocol, and remove the property §6.4 relies
on: that nothing in a discovery document is trusted beyond its origin. Topology (c) gets most of the
benefit, no platform code in the hot path, without giving that up. If it is to be considered, it should
be after (c) has been run.

## 5. Migration paths

Each path starts from what an organisation runs today and ends with clients using one origin, one key
format and one discovery document. The verbs are those of the Agentics hosting kit on an unreleased
branch; the steps are the same for any implementation. Each step says whether it was run.

### You run LiteLLM today

1. **Leave the proxy as it is and put the platform in front** (`WithLiteLlmCatalog`: the proxy's address
   and its master key). *Run:* a proxy started by hand with its own `model_list` and a key of its own
   answered `200` on that key before and after the platform was added; the platform does not touch
   existing keys.
2. **Import the catalogue.** The platform reads the proxy's model list. *Run:* of five entries one was
   imported; skipped were a wildcard entry (a pattern is not a model), a model without a geography, an
   embedding model, and a name that is not a valid platform-model id (§5.4). Expect to add a geography
   to each model you want offered; the kit reads it from `model_info` (`aip_geography`, `aip_family`).
3. **Start in full mode.** *Run:* columns 6 and 10, no failing rows. Each platform credential gets a
   virtual key in the proxy with the registration's models and limits; the proxy wants its keys to begin
   with `sk-`.
4. **Move applications over** one at a time: point them at the platform origin, let them register and
   mint a platform key, retire their old proxy key. Old and new keys work side by side. *Not run as a
   procedure;* the coexistence in step 1 is what was measured.
5. **Optionally switch to passthrough** (`DataPlane = Passthrough`) to take the platform out of the body
   path. *Run:* columns 7, 9, 11. You lose `token_limit_exceeded` (the proxy's own `429` arrives, with
   the key's hash in the message) and the echoed `model`. Until P1 and P3 are settled, full mode is the
   one without a failing row.
6. **If the proxy translates Messages** for providers that only speak the OpenAI API
   (`TranslatedMessages = true`): `count_tokens` depends on the provider, and Draft 2 has no way to
   advertise the translation. *Run:* columns 8, 9, 11.

A new installation uses `AsLiteLlm` on an upstream instead of step 1: the AppHost runs the proxy and
writes its configuration ([08-litellm](dotnet/08-litellm)).

### You call OpenAI directly today

Everything here ran against a local stand-in for the provider and its administration API (A). No call
was made to the real service.

1. **Shared key** (`WithOpenAI`): the platform holds the organisation's key; applications get platform
   keys. *Run:* column 12. Usage per application is the platform's own count.
2. **A project and a service-account key per registration** (`WithOpenAIProjects`, needs an admin key):
   the provider then also separates usage and limits per registration. *Run:* column 13. The provider
   chooses the key values, so the platform has to store them (P10). Whether the real provider refuses a
   limit above the organisation's own cap, and how long a deleted key keeps working, was not measured.
3. **Passthrough** on top of 2. *Run:* column 14. Same two losses as with LiteLLM, and the provider's
   `429` names the project and the organisation.
4. Caller context is not sent to the provider in any of these (P4). Set the boundary to match where the
   provider processes ([02-openai](dotnet/02-openai)).

### You run Foundry today, perhaps behind API Management

1. **Foundry as a plain upstream behind the platform** (topology a). *Run against the Foundry emulator
   only:* [04-foundry](dotnet/04-foundry). Per its documentation a real Foundry resource has resource-wide
   keys, so there the platform does all per-application work; the key per platform key that example 04
   mirrors is an extension of the emulator.
2. **API Management between the platform and Foundry**, a subscription per platform credential
   (topology b). *Not run.*
3. **API Management as the origin** (topology c): the control plane writes products, subscriptions and
   policies; the gateway serves the data plane alone. *Not run;* designed, with the expected gaps listed
   in F22. This is the path with the least new infrastructure for an organisation that already has the
   gateway, and the one to test next.

### You use a hosted routing gateway or a provider's Messages API

Shared key behind the platform, full mode (`WithVercelAIGateway`, `WithAnthropic`). *Run against
stand-ins:* columns 15 and 17, failing only the caller-context rows (P4). Passthrough with a shared key
(columns 16, 18) enforces no limits and is not a migration step.

### The order we would recommend

Start with (a) in every case: it is the only one with no failing row today, and it needs nothing from the
upstream but one key. Move to
(b) when the hop or the duplicated parsing costs something you can measure, and only for upstreams that
can hold a key per credential. Treat (c) as a target for organisations whose gateway is already their
front door, once it has been run.
