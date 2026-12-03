# Release 0.2.0: Nullable maps and exceptions

**Status:** released 2026-12-03, updated 2026-12-03. Merged into `main` in [#19](https://github.com/Maviray/mapper/pull/19), tagged `v0.2.0`, and published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.2.0).

Release 0.2.0 fixes two defects found after 0.1.0 shipped, and adds tests for the documented behaviour that had none. The [nullable maps and exceptions spec](specs/2026-12-03-nullable-map-and-exceptions-design.md) is the design. Work items are GitHub issues in the milestone [v0.2.0](https://github.com/Maviray/mapper/milestone/2).

| Work item | Scope | Status |
| --- | --- | --- |
| Nullable maps and exceptions spec | Design of the release and its work item | Approved, 2026-12-03. Design: [nullable maps and exceptions](specs/2026-12-03-nullable-map-and-exceptions-design.md) |
| [#17](https://github.com/Maviray/mapper/issues/17) | Map an empty nullable struct map as the struct (FU-01), let exceptions from user code through (FU-02), document filling an existing collection (FU-03), add the missing tests (FU-04), and date the 0.1.0 spec (FU-05) | Done, 2026-12-03, merged in [#18](https://github.com/Maviray/mapper/pull/18). Plan: [issue 17](plans/2026-12-03-issue-17-nullable-map-and-exceptions.md). Log: [issue 17](execution-logs/2026-12-03-issue-17-nullable-map-and-exceptions.md) |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when a plan was carried out.
