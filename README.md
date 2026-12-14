# AI Platform Protocol

An open HTTP protocol between an organisation's **AI platform** and the software that
uses it. Applications, developer tools and build pipelines are given one value, the
platform URL, and find everything else from there:

| Layer | What it does |
|---|---|
| **L0 discovery** | A document at `/.well-known/ai-platform` says where to sign in, which model roles exist and where data may go. |
| **L1 sign-in** | People use the OAuth 2.0 device flow (RFC 8628). Pipelines exchange their CI identity token for a short-lived platform token (RFC 8693), so no secret is stored in CI. |
| **L2 control plane** | Under `/api/v1`: an application is registered, *requests* models per stage, and the platform *grants* them under policy, with approval where the stage needs it. Keys are minted, staged and committed. |
| **L3 data plane** | Fixed paths compatible with the OpenAI API and the Anthropic Messages API, so unmodified SDKs and tools work against the platform. |

Status: **Draft 3, 2026-12-14, published for comment.** Draft 3 defines what an
upstream is and what the platform must do at that boundary: platform-owned request
members, filtered upstream answers, truthful limits and geography, and when a new key
is usable. It is not purely additive (see `CHANGELOG.md`). No implementation is
conforming yet. Paths, member names and identifiers may change before 1.0 is final.
The open questions are listed in Appendix A of the specification.

Read it rendered at **https://aiplatformprotocol.com**.

All organisations, people and hosts in the examples (Tangkraft, `ai.tangkraft.test`)
are fictional.

## This repository

This repository is the source of the protocol. The text here is the specification;
the website only renders it.

| Path | What it is |
|---|---|
| `draft/ai-platform-1.md` | The current draft of `ai-platform/1`. |
| `CHANGELOG.md` | What changed between published drafts. |

Versions:

- Each published draft is tagged `draft-N` (`draft-1` is the first). The draft number
  and date also stand in the document header.
- When 1.0 is final it moves to `1.0/ai-platform-1.md` and is tagged `v1.0`. A final
  version is never edited afterwards; corrections go into a new version.

## Commenting

See [CONTRIBUTING.md](CONTRIBUTING.md). Issues and pull requests here, or the feedback
form on the site.

## Licence

The specification is licensed under CC-BY-4.0. See `LICENSE`.
