# Release 0.6.0: Constructor members and paths

**Status:** released 2026-12-15, updated 2026-12-15. Merged into `main` in [#58](https://github.com/Maviray/mapper/pull/58), tagged `v0.6.0`, and both packages published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.6.0). The marketplace serves the updated plugin from `main`.

Release 0.6.0 closes the silent drops that 0.5.0's review found outside its scope. A `ForMember` on a member the constructor sets is honoured or reported, a constructor parameter that gets no value is reported, and `ForPath` rejects a path that doesn't start at the destination. It also closes the review's minor findings. Configurations that 0.5.0 accepted while dropping a value now fail the check or throw when declared, so this is a minor release. Work items are GitHub issues in the milestone [v0.6.0](https://github.com/Maviray/mapper/milestone/7).

| Work item | Scope | Status |
| --- | --- | --- |
| Constructor members and paths spec | Design of the checks for constructor members and `ForPath` paths, and of the minor findings | Approved, 2026-12-15. Design: [constructor members and paths](specs/2026-12-15-constructor-members-and-paths-design.md) |
| [#52](https://github.com/Maviray/mapper/issues/52) | Honour or report a `ForMember` on a member the constructor sets (CP-01 to CP-05, CP-14) | Merged, 2026-12-15, in [#55](https://github.com/Maviray/mapper/pull/55). CP-13, the README, is on `release/v0.6.0`. Plan: [constructor members](plans/2026-12-15-issue-52-constructor-members.md), log: [constructor members](execution-logs/2026-12-15-issue-52-constructor-members.md) |
| [#53](https://github.com/Maviray/mapper/issues/53) | Reject a `ForPath` whose path doesn't start at the destination (CP-06) | Merged, 2026-12-15, in [#56](https://github.com/Maviray/mapper/pull/56). Plan: [ForPath paths](plans/2026-12-15-issue-53-forpath-paths.md), log: [ForPath paths](execution-logs/2026-12-15-issue-53-forpath-paths.md) |
| [#54](https://github.com/Maviray/mapper/issues/54) | Close the minor findings from #46's review (CP-07 to CP-11) | Merged, 2026-12-15, in [#57](https://github.com/Maviray/mapper/pull/57). Plan: [review minors](plans/2026-12-15-issue-54-review-minors.md), log: [review minors](execution-logs/2026-12-15-issue-54-review-minors.md) |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when each plan was carried out.
