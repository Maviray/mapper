# Release 0.3.0: Depth limit and dependency injection

**Status:** released 2026-12-03, updated 2026-12-03. Merged into `main` in [#28](https://github.com/Maviray/mapper/pull/28), tagged `v0.3.0`, and both packages published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.3.0).

Release 0.3.0 makes the nesting limit configurable and adds a dependency-injection package. It also takes in two minor follow-ups from the review of #17. The [depth limit and dependency injection spec](specs/2026-12-03-depth-limit-and-dependency-injection-design.md) is the design. Work items are GitHub issues in the milestone [v0.3.0](https://github.com/Maviray/mapper/milestone/3).

| Work item | Scope | Status |
| --- | --- | --- |
| [#22](https://github.com/Maviray/mapper/issues/22) | Name the runtime's conversion exceptions in the `IObjectMapper` docs, and pin a collection's partial fill. Tests and docs only, so it has no plan or log. | Done, 2026-12-03, merged in [#23](https://github.com/Maviray/mapper/pull/23) |
| Depth limit and dependency injection spec | Design of the two features and their work items | Approved, 2026-12-03. Design: [depth limit and dependency injection](specs/2026-12-03-depth-limit-and-dependency-injection-design.md) |
| [#24](https://github.com/Maviray/mapper/issues/24) | Make the nesting limit configurable (NL-01 to NL-04), with a stack check added after the review (NL-05) | Done, 2026-12-03, merged in [#26](https://github.com/Maviray/mapper/pull/26). Plan: [issue 24](plans/2026-12-03-issue-24-configurable-nesting-limit.md). Log: [issue 24](execution-logs/2026-12-03-issue-24-configurable-nesting-limit.md) |
| [#25](https://github.com/Maviray/mapper/issues/25) | Add a dependency-injection package (DI-01 to DI-05) | Done, 2026-12-03, merged in [#27](https://github.com/Maviray/mapper/pull/27). Plan: [issue 25](plans/2026-12-03-issue-25-dependency-injection-package.md). Log: [issue 25](execution-logs/2026-12-03-issue-25-dependency-injection-package.md) |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when a plan was carried out.
