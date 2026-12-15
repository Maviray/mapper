# Release 0.5.0: No silent drops

**Status:** released 2026-12-15, updated 2026-12-15. Merged into `main` in [#49](https://github.com/Maviray/mapper/pull/49), tagged `v0.5.0`, and both packages published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.5.0). The marketplace serves the updated plugin from `main`.

Release 0.5.0 makes the configurations that drop a value without an error fail instead, as early as each case allows, and says in the Claude Code skill that `ReverseMap`'s map is checked. Configurations that 0.4.1 accepted while dropping a value now throw, so this is a minor release. Work items are GitHub issues in the milestone [v0.5.0](https://github.com/Maviray/mapper/milestone/6).

| Work item | Scope | Status |
| --- | --- | --- |
| No silent drops spec | Design of the checks for `ForPath` and `ForMember`, and of the `ReverseMap` note | Approved, 2026-12-14. Design: [no silent drops](specs/2026-12-14-no-silent-drops-design.md) |
| [#46](https://github.com/Maviray/mapper/issues/46) | Fail loudly where `ForPath` and `ForMember` drop a value (SD-01 to SD-07, SD-09, SD-10) | Merged, 2026-12-15, in [#48](https://github.com/Maviray/mapper/pull/48). SD-07, the README, is on `release/v0.5.0`. Plan: [issue 46](plans/2026-12-14-issue-46-no-silent-drops.md). Log: [issue 46](execution-logs/2026-12-14-issue-46-no-silent-drops.md) |
| [#47](https://github.com/Maviray/mapper/issues/47) | Say in the skill that `ReverseMap`'s map is checked (SD-08). Docs only, so it has no plan or log. | Shipped, 2026-12-15, in [#49](https://github.com/Maviray/mapper/pull/49): a change to the skill made on `release/v0.5.0` when the release was cut |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when a plan was carried out.
