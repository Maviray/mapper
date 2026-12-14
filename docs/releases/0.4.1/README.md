# Release 0.4.1: Claude Code plugin and review minors

**Status:** released 2026-12-14, updated 2026-12-14. Merged into `main` in [#43](https://github.com/Maviray/mapper/pull/43), tagged `v0.4.1`, and both packages published to GitHub Packages with a [GitHub release](https://github.com/Maviray/mapper/releases/tag/v0.4.1). The marketplace lists the plugin since [Maviray/claude-plugins#6](https://github.com/Maviray/claude-plugins/pull/6).

Release 0.4.1 adds the `maviray-mapper` Claude Code plugin, which the public marketplace lists like the other Maviray libraries' plugins, and closes the three minor findings left from #33's review. Neither changes the public API, so this is a patch release. Work items are GitHub issues in the milestone [v0.4.1](https://github.com/Maviray/mapper/milestone/5).

| Work item | Scope | Status |
| --- | --- | --- |
| Claude Code plugin spec | Design of the plugin, its skill, how it is checked and how it reaches the marketplace | Approved, then withdrawn, 2026-12-03; reinstated 2026-12-14 (CP-10 to CP-12). Design: [Claude Code plugin](specs/2026-12-03-claude-code-plugin-design.md) |
| [#38](https://github.com/Maviray/mapper/issues/38) | Add the plugin and its skill (CP-01 to CP-06, CP-11) | Done, 2026-12-14, merged in [#42](https://github.com/Maviray/mapper/pull/42). The baseline runs of 2026-12-03 were merged in [#39](https://github.com/Maviray/mapper/pull/39). Plan: [issue 38](plans/2026-12-03-issue-38-claude-code-plugin.md). Log: [issue 38](execution-logs/2026-12-03-issue-38-claude-code-plugin.md) |
| [#40](https://github.com/Maviray/mapper/issues/40) | Close the three minor findings from #33's review: before-and-after tests for every `AddMapper` failure path, the mapper created before anything is registered, and "up to 256" in `MappingRecursionException`'s summary. Tests and a small reorder, so it has no plan or log. | Done, 2026-12-14, merged in [#41](https://github.com/Maviray/mapper/pull/41) |

## Layout

- `specs/`: designs for this release.
- `plans/`: the steps for each work item.
- `execution-logs/`: what happened when a plan was carried out.
