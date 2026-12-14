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

## 2026-12-14: the reinstated work

Branch `feature/38-maviray-mapper-plugin`, cut from `develop` at e2e4a93. Its first commit (5445622) moved the release folder to `0.4.1` and recorded the reinstatement (CP-10 to CP-12).

### The test bed, rebuilt

The scratchpad had been cleared since 2026-12-03, so the test bed was rebuilt from a script, with the same sources and scenarios. The packages were packed as `0.4.1-local.1`, to match the release.

### Task 2: the plugin and the skill (1d7884e)

- **Samples first:** a `Samples` project in the test bed holds every C# sample the skill shows. It runs 21 checks, and all of them pass.
- **What the probes settled:**
  - there is no flattening;
  - `ForCtorParam` ignores case;
  - `ConstructUsing` is followed by member mapping;
  - a false `Condition` leaves the member;
  - `ForMember` on a nested member throws `ArgumentException`;
  - `?.` in `MapFrom` fails with CS8072;
  - for a pair declared twice, the last declaration wins;
  - `ForPath` with a missing source creates the nested object with `null` members.
- **The files:** the manifest with CP-01's values, `SKILL.md`, and four references: `api.md`, `behaviour.md`, `dependency-injection.md` and `installing.md`.
- **Checks:**
  - all 13 C# blocks were found in the samples;
  - the description is 602 characters and starts "Use when";
  - `claude plugin validate` passes with two warnings: no `version`, and no icon;
  - no wording names another project;
  - each "(from 0.x)" marker of the plan's Review Focus is present.

### Task 3: the with-skill runs (86a2132)

Each run was built, run and read by the executor.

| Scenario | Run 1 | Run 2 |
| --- | --- | --- |
| 1 | Pass | Pass |
| 2 | Pass | Pass |
| 3 | Pass | Pass |
| 4 | Pass, with a nested map so that `Shipping` is `null` without an address | Pass, the same |
| 5 | Pass | Pass |
| 6 | Pass | Pass |
| 7 | Pass | Pass |

**A gap in `installing.md`.** Scenario 7's runs passed, but showed two problems:
- `dotnet nuget add source` clashes with a repository `nuget.config` that already lists `maviray`;
- nothing said how to choose a version.

The fix names the user-level NuGet config with `--configfile`, and points at the releases and at `Directory.Packages.props`. Scenario 7 then ran twice more, and both runs passed.

### Task 4: the rules and the records (c4b4597, and this commit)

`CONTRIBUTING.md` gains CP-06's rule: an API change updates the skill in the same pull request, and the review checks it.

### Rulings, 2026-12-14

- The skill was built although no baseline run failed: the maintainer reinstated it (CP-10), and CP-11 sets its checks.
- The test bed was rebuilt from a script after the scratchpad was cleared.
- `plugin.json` has no `version` and no icon, like `maviray-material`.
- `installing.md` was fixed although scenario 7 passed, because the runs showed a command that fails in some repositories.

### Review

A fresh reviewer read the whole branch, e2e4a93..c2bbdc7, and found no critical issue.

**What it checked:**
- every statement against `src/`, `tests/` and the tagged sources, with probes;
- the test bed, the sample checker and `claude plugin validate`;
- the build (0 warnings, 164 tests pass).

**Fixed on this branch,** each statement now pinned by a check in the test bed's samples:
1. **`Include` and derived types.** A base map is used for a derived source but builds the base destination, so the AutoMapper table no longer suggests `Include` is unneeded.
2. **`ForPath` and records.** `ForPath` skips, without an error, a nested object it can't create, such as a record. The skill now states the condition, and points records at a map for the nested type.
3. **This log's line endings.** It had been committed with `\r\r\n`, and is now LF.
4. **Wrong facts:**
   - before 0.2.0, delegates already threw their exceptions as they were;
   - a marker the code doesn't support was removed;
   - mapping an `IQueryable` runs it, and navigations that aren't `Include`d are `null`;
   - `DateTimeOffset`, `DateOnly` and `TimeSpan` aren't converted to text;
   - an unchecked map leaves an unmapped member at its default, silently;
   - private and `init` setters are mapped;
   - for a pair declared twice, which declaration wins isn't defined under assembly scanning;
   - an abstract profile can't be passed directly;
   - the NuGet error codes, and where `dotnet add package` fits.
5. **The description** now names the API only inside a project that references the package, and the overview says the skill doesn't apply to an AutoMapper project.
6. **`SKILL.md`** gains the short install step that CP-02 asks for.
7. **Docs:** `docs/README.md`'s status date, and the design's approaches row, which no longer names a private repository.

**Left for later, as minor:** `ReverseMap` declares a map that `AssertConfigurationIsValid` checks like any other, so code moved from AutoMapper can fail at startup. It fails loudly, with the unmapped members named.

**Recommendation passed to the maintainer:** `ForPath`'s silent skip is worth an issue in the library itself.
