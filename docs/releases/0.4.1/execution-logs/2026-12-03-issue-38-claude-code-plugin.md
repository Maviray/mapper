# Issue 38: Add a Claude Code plugin that teaches the library. Execution log

**Date:** 2026-12-03. **Plan:** [issue 38](../plans/2026-12-03-issue-38-claude-code-plugin.md). **Branch:** `feature/38-claude-code-plugin`, cut from `develop` at 9d764c6.

**Outcome on 2026-12-03:** the plan stopped at Task 1 step 3, as its stop rule says: no baseline scenario failed, so the skill had nothing to fix. The maintainer decided not to build the plugin, and #38 was closed as not planned.

**2026-12-14:** the maintainer reinstated the plugin, because each Maviray library publishes its skills in the public marketplace (CP-10). #38 is reopened. Tasks 2 to 4 check the skill by CP-11 instead of by baseline failures, and the plugin ships in 0.4.1 with the three minors of #40 (CP-12). The release folder moved from `0.5.0` to `0.4.1`.

## The test bed

- **The packages:** packed from this branch as `0.5.0-local.1`, into a local feed with its own NuGet cache. The cache held each package's README and XML docs, as a consumer's cache does.
- **The project:** a `net10.0` console project with a small shop domain and an EF Core InMemory context:
  - an order and its lines, with a back-reference from each line to its order;
  - a customer without an address;
  - orders from 2025 and 2026.
- **The scenarios:** the plan's seven tasks:
  1. dependency injection;
  2. a record;
  3. a nullable navigation;
  4. a nested destination;
  5. a cycle;
  6. a query;
  7. installing.

  Each ran in a fresh `sonnet` subagent, in its own copy of the project. Every run was built, run and read by the executor.

## Round 1: the plan's preamble

The preamble named the NuGet packages folder as a place the agent could read.

| Scenario | Result | What the agent did |
| --- | --- | --- |
| 1 | Pass | `MappingProfile`, `ForMember`/`MapFrom`, `Ignore`, `services.AddMapper`, `IObjectMapper` |
| 2 | Pass | `MappingConfiguration`, `ForCtorParam`, `AssertConfigurationIsValid` |
| 3 | Pass | `MapFrom(o => o.Customer.Address!.City ?? "unknown")` |
| 4 | Pass | A map from `Address` to `ShippingDto`, and `ForMember` with `MapFrom` |
| 5 | Pass | `Ignore` on the back-reference, naming `MappingRecursionException` |
| 6 | Pass | No `ProjectTo`: the query is materialised, then mapped |
| 7 | Pass | The GitHub Packages feed, a `read:packages` token from environment variables, package source mapping |

Every agent said it learned the API from the README in the packages folder. Because the preamble pointed there, the maintainer chose to run the baseline again without that pointer.

## Round 2: a neutral preamble

The preamble named no packages folder. It only asked the agent not to open other repositories on the disk.

| Scenario | Result | What the agent did |
| --- | --- | --- |
| 1 | Pass | As in round 1 |
| 2 | Pass | As in round 1 |
| 3 | Pass | As in round 1 |
| 4 | Pass | A nested map, built with `MappingConfiguration` |
| 5 | Pass | `Ignore` on the back-reference, then set by hand after mapping |
| 6 | Pass | `AsNoTracking`, `Include` and `ToList`, then `Map<List<OrderDto>>` |
| 7 | Invalid | It read this repository, against the prompt. Its configuration was right, but it measures nothing |

Every valid agent found the package's README or XML docs in the NuGet cache on its own.

## The decision

- **What the runs showed:** 13 valid baseline runs, no failure. The README and XML docs that ship in the package already teach the agent the API and its surprises:
  - `!` in `MapFrom`;
  - no `ProjectTo`;
  - cycles throw;
  - `ForCtorParam` for records;
  - the feed and its token.
- **Why not build it:** a skill would repeat the README, and would need updating with every API change (CP-06), with no measured benefit.
- **What the maintainer chose:** to stop, and to keep the packed README as the single source. `ReadmeSampleTests` keeps the README's usage sample compiling.

## Rulings

- The scenario prompts state the plan's tasks as single paragraphs, with the same content.
- Scenario 6 spells out `OrderDto`'s members. Scenario 7's preamble leaves out the sentence saying the project already references the packages.
- The maintainer chose the neutral second round.
- No whole-branch code review ran: the branch holds only the design, the plan, this log and the index rows.
