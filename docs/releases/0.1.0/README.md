# Release 0.1.0: The mapper

**Status:** released 2026-12-03, updated 2026-12-03. Merged into `main` in [#14](https://github.com/Maviray/mapper/pull/14), tagged `v0.1.0`, and published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.1.0).

Release 0.1.0 is the first release of the mapper engine, with nullable annotations and a test for every documented feature. The behaviour changes only where the spec decided it: the defects found in the review of #5 (MP-13), the recursion exception's message (MP-14) and nullable struct destinations (MP-15). The [mapper engine spec](specs/2026-12-02-mapper-engine-design.md) is the design. Work items are GitHub issues in the milestone [v0.1.0](https://github.com/Maviray/mapper/milestone/1).

| Work item | Scope | Status |
| --- | --- | --- |
| Mapper engine spec | Design of the release and its four work items | Approved, 2026-12-02. Design: [mapper engine](specs/2026-12-02-mapper-engine-design.md) |
| [#5](https://github.com/Maviray/mapper/issues/5) | Add the engine and its tests (MP-03, step 1) | Done, 2026-12-02, merged in [#9](https://github.com/Maviray/mapper/pull/9). Plan: [issue 5](plans/2026-12-02-issue-5-add-engine.md). Log: [issue 5](execution-logs/2026-12-02-issue-5-add-engine.md) |
| [#6](https://github.com/Maviray/mapper/issues/6) | Test every documented feature (MP-06), and fix the five defects found in the review of #5 (MP-13) | Done, 2026-12-02, merged in [#10](https://github.com/Maviray/mapper/pull/10). Plan: [issue 6](plans/2026-12-02-issue-6-test-documented-features.md). Log: [issue 6](execution-logs/2026-12-02-issue-6-test-documented-features.md) |
| [#7](https://github.com/Maviray/mapper/issues/7) | Annotate for nullable reference types (MP-04, MP-05), and correct the recursion exception's message (MP-14) | Done, 2026-12-02, merged in [#11](https://github.com/Maviray/mapper/pull/11). Plan: [issue 7](plans/2026-12-02-issue-7-nullable-annotations.md). Log: [issue 7](execution-logs/2026-12-02-issue-7-nullable-annotations.md) |
| [#12](https://github.com/Maviray/mapper/issues/12) | Map a nullable struct destination through the map for its struct (MP-15) | Done, 2026-12-02, merged in [#13](https://github.com/Maviray/mapper/pull/13). Plan: [issue 12](plans/2026-12-02-issue-12-nullable-struct-destination.md). Log: [issue 12](execution-logs/2026-12-02-issue-12-nullable-struct-destination.md) |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when a plan was carried out.
