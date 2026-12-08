# Contributing

This is a draft published to collect comments. The most useful contribution right now
is a reasoned objection, a missing case, or "we already do this differently, and here
is why".

## How to comment

- **On the site.** Every page of aiplatformprotocol.com links to a feedback form.
  You can comment on the draft as a whole, on one section, or on one of the open
  issues in Appendix A. Say which section you mean; the section numbers (`§8.7`) are
  stable within a draft.
- **On GitHub.** Open an issue for a question or an
  objection, and a pull request for a correction, an ambiguity, a missing example, or
  anything that is simply wrong. Open an issue first for anything that changes what an
  implementation must do.

Comments are read by the editors, the authors of the draft at Agentics. They are not
published on the site unless you ask for that and say how you want to be credited. How
comments and any email address you leave are handled is described at
aiplatformprotocol.com/privacy.

## Editorial process

- The specification lives in one file, `draft/ai-platform-1.md` in this repository. The site is
  generated from it: a merged change is published when the site is rebuilt.
- Each published draft is numbered (Draft 1, Draft 2, …) and dated in the document
  header. Section numbers may change between drafts, never within one.
- An open issue is closed by a change to the text, and the change says which issue it
  closes. Issues that are decided against stay recorded with the reason.
- Version 1.0 is final when the open issues are closed and a conformance suite exists.
  Until then, nothing in the draft is stable.

Rules the text keeps:

- **Normative language is RFC 2119**, in capitals, and only where a requirement is
  genuinely meant. Prose that explains *why* a requirement exists is the point of the
  document and should survive every edit.
- **Examples use the fictional operator Tangkraft** and `.test` hosts. No real
  organisation, person or product is named as an example.
- Ports, paths and identifiers that belong to one implementation are not normative and
  must not be written as though they were.

## Licence

By contributing you agree that your contribution is licensed under CC-BY-4.0.
