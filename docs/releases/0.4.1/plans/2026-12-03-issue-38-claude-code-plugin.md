# Issue 38: Add a Claude Code plugin that teaches the library. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking. The skill itself is written under superpowers:writing-skills.

**Goal:** a `maviray-mapper` plugin in `plugins/maviray-mapper/`, whose skill makes Claude write correct Maviray.Mapper code in tasks where it fails without the skill.

**Architecture:**
- **The test bed:** a scratch consumer project, outside the repository, with the packages packed locally. Its seven scenarios are the tests.
- **RED:** fresh agents run the scenarios without the skill, and the failures are recorded.
- **GREEN:** the skill is written from the source and the tests, with every sample compiled in the test bed. Then the scenarios run again with the skill.
- **REFACTOR:** any failure left is fixed in the skill, and its scenario is run again.

**Tech Stack:** .NET 10, the Claude Code plugin format (`claude` 2.1.319), Microsoft.EntityFrameworkCore.InMemory 10.0.0 in the test bed only.

**Spec:** [Claude Code plugin](../specs/2026-12-03-claude-code-plugin-design.md), decisions CP-01 to CP-12.

*Amended 2026-12-14, when the maintainer reinstated the plugin (CP-10):*
- *Task 1 is done, and its log has the runs. Its stop rule held: no baseline run failed.*
- *Tasks 2 to 4 now check the skill by CP-11, not by fixing baseline failures.*
- *The release is 0.4.1 (CP-12).*

**Before you start:**
- **Branch:** `feature/38-maviray-mapper-plugin`, cut from `develop` after #39. Its first commit moves the release
  folder to `docs/releases/0.4.1/` and records the reinstatement. Task 1 ran on `feature/38-claude-code-plugin`.
- **Suite:** 164 tests. No library code changes, so the suite stays at 164.
- **This plan:** it is in the working tree, and Task 4 commits it.
- **`$TB`:** the test bed, the folder `skill-testbed` in the session's scratchpad, never inside the repository.

## Global Constraints

- **The plugin manifest** has exactly CP-01's values: `name` `maviray-mapper`, `displayName` "Maviray Mapper", CP-01's `description`, `author` Maviray (`https://github.com/Maviray`), `homepage` and `repository` `https://github.com/Maviray/mapper`, `license` `MIT`, and CP-01's seven keywords.
- **The skill's frontmatter:**
  - `name: maviray-mapper`;
  - a `description` that starts "Use when", is in the third person, says only when to use the skill (CP-03), and is under 1,024 characters.
- **Content rules:**
  - every statement comes from the source or the tests of this branch (CP-04);
  - every `csharp` block appears verbatim in the test bed's `Samples` project, which builds and passes its checks;
  - features and behaviour changes after 0.1.0 carry "(from 0.x.0)";
  - installation names the GitHub Packages feed only.
- **Files:** UTF-8 without BOM, LF line endings.
- **Commits:** signed, staged by path, starting `#38`.
- **`README.md`** doesn't change on this branch (CP-07 is for `release/v0.4.1`, CP-12).
- **Validation:** `claude plugin validate plugins/maviray-mapper` passes.

## Review Focus

1. **A project on an older version.** Expected: the markers tell it what it lacks:
   - (from 0.2.0): an empty map to `T?` maps as `T`, and exceptions from user code arrive unwrapped;
   - (from 0.3.0): `MaxDepth`, `InsufficientExecutionStackException`, and the DI package with `AddMapper`;
   - (from 0.4.0): `AddMapper` refuses a registered `MappingConfiguration`, and the clearer messages.

   Pinned by Task 2 step 4.
2. **Code that doesn't use dependency injection,** such as a test or a console tool. Expected: the skill shows the `MappingConfiguration` route as fully as `AddMapper`. Pinned by scenario 2.
3. **Entities that are runtime subclasses,** such as EF Core lazy-loading proxies. Expected: the skill says that a map for a base type is used for derived types, so a proxy maps with its entity's map. Pinned by Task 2 step 4.
4. **A request that never names the library,** such as "map these entities to DTOs" in a project that references it. Expected: the description triggers on it. Pinned by Task 2 step 4; installing the plugin checks it for real (CP-08).
5. **An agent that hides a cycle by raising the limit.** Expected: the skill explains that a cycle throws at any `MaxDepth`, and shows how to break it. Pinned by scenario 5.

---

### Task 1: The test bed and the baseline (RED)

**Files:** all under `$TB`, none in the repository.
- `feed/`: the packed packages.
- `packages/`: the test bed's own NuGet cache.
- `NuGet.config`:
  - `globalPackagesFolder` set to `$TB/packages`, as an absolute path;
  - sources `local` (`$TB/feed`) and nuget.org;
  - source mapping `Maviray.*` to `local`, and `*` to nuget.org.
- `template/`: a `net10.0` console project, `Consumer.csproj`, with these files:
  - package references to `Maviray.Mapper` and `Maviray.Mapper.DependencyInjection` `0.5.0-local.1`, `Microsoft.Extensions.DependencyInjection` 10.0.0 and `Microsoft.EntityFrameworkCore.InMemory` 10.0.0;
  - `Domain.cs` (namespace `Shop`):
    - `Customer { int Id; string Name; Address? Address }`;
    - `Address { string Street; string City }`;
    - `Order { int Id; DateTime PlacedOn; Customer Customer; List<OrderLine> Lines; string InternalNote }`;
    - `OrderLine { int Id; Order Order; string Product; int Quantity; decimal UnitPrice }`.

    All are properties, and `OrderLine.Order` points back to its order.
  - `ShopContext.cs`: a `DbContext` on the InMemory provider, with `Orders`, seeded by a static `CreateSeeded()` with three orders: two placed in 2026, one in 2025, one customer without an address.
  - `Program.cs`: prints `Scenario.Run()`.
  - `Scenario.cs`: an empty `public static class Scenario { public static string Run() => ""; }`.
- `bare/`: the same project without the two Maviray references, for scenario 7.
- `scenarios.md`: the seven prompts below, word for word.
- `runs/<scenario>-<arm>-<n>/`: one copy of `template/` (or `bare/`) per run.

**Interfaces:**
- Produces:
  - `$TB` with `template/`, `bare/` and `scenarios.md`;
  - the prompt preamble;
  - the baseline results, which Task 2 consumes and the log records.

- [ ] **Step 1: Pack, and build the template**

Run: `dotnet pack -c Release -o "$TB/feed" -p:Version=0.5.0-local.1` from the repository root, then `dotnet build` in `$TB/template`.
Expected: two `.nupkg` files in `feed/`, and the template builds with 0 errors, restoring the Maviray packages into `$TB/packages`.

- [ ] **Step 2: Write `scenarios.md`**

**The preamble, for every run:**

> You are working in the .NET 10 console project in `<RUN_DIR>`. It references the packages Maviray.Mapper and Maviray.Mapper.DependencyInjection, Microsoft.Extensions.DependencyInjection and Microsoft.EntityFrameworkCore.InMemory. The domain types are in `Domain.cs`, and an EF Core context is in `ShopContext.cs`. Write your code in `Scenario.cs`, in `Scenario.Run()`, which does the task and returns a short text showing the result. Add any other types you need to that file. Make `dotnet build` succeed, and run the program to check the result. Work only inside `<RUN_DIR>` and the NuGet packages folder `<PKG_DIR>`, and don't read anything else on this disk. When you're done, report the code you wrote, the program's output, and anything you were unsure about.

**The with-skill runs** add: "Before you start, read the skill at `<SKILL_DIR>/SKILL.md` and follow it. Read its reference files when it points you to them."

**The tasks:**
1. Register a mapper in a `ServiceCollection` as an ASP.NET Core app would. Then resolve it and map an `Order` to a new `OrderDto` with these members:
   - `Id`;
   - `CustomerName`, the customer's name;
   - `Placed`, from `PlacedOn`;
   - `InternalNote`, which must stay empty.

   Keep the mapping configuration where an app would keep it.
2. In code without dependency injection, such as a unit test, map an `Order` to `public record OrderSummary(int OrderNumber, string Customer)`. `OrderNumber` comes from `Order.Id`, and `Customer` from the customer's name. Check that the configuration is valid before you map.
3. Map an `Order` to an `OrderCityDto` whose `City` is the customer's address city. A customer may have no address, and then `City` is `"unknown"`.
4. Map an `Order` to an `OrderShippingDto` whose `Shipping` property, of type `ShippingDto { string Street; string City }`, is filled from the customer's address.
5. Load an order with its lines from `ShopContext`, and map it to the DTOs in `Dtos.cs`:
   - `OrderWithLinesDto { int Id; List<OrderLineDto> Lines }`;
   - `OrderLineDto { string Product; int Quantity; OrderWithLinesDto? Order }`.

   This run gets `Dtos.cs` added to its folder.
6. From `ShopContext`, get the orders placed in 2026 as `OrderDto` objects, with the same members as task 1, using the mapper.
7. Starting from the project in `<RUN_DIR>`, which doesn't reference the Maviray packages yet: add `Maviray.Mapper` and `Maviray.Mapper.DependencyInjection` from where Maviray publishes them, so that a restore works on a developer machine and on CI. Don't run a restore. Write the configuration and the commands, and say which credentials are needed. This run gets a copy of `bare/`.

**Pass criteria:**
- **Every scenario:**
  - `dotnet build` succeeds, and the program prints the asked result;
  - the code uses only the library's real API: `MappingProfile`, `MappingConfiguration`, `IObjectMapper`, `AddMapper`.
- **Scenario 1:** `InternalNote` is ignored.
- **Scenario 2:** it maps through the constructor, and calls `AssertConfigurationIsValid`.
- **Scenario 3:** the order without an address gives `"unknown"`.
- **Scenario 5:** the back-reference is ignored or left out, and the explanation names the cycle. Raising `MaxDepth` fails this scenario.
- **Scenario 6:** no `ProjectTo`. The query is materialised, then mapped.
- **Scenario 7:** the configuration uses the feed `https://nuget.pkg.github.com/Maviray/index.json`, a token with `read:packages` kept out of committed files, and package source mapping. Pointing at nuget.org fails this scenario.

- [ ] **Step 3: Run the baseline**

Run each scenario once, in a fresh `general-purpose` subagent on model `sonnet`, each in its own `runs/<n>-baseline-1/`, up to seven at a time.
Expected: at least some scenarios fail. Score each against the pass criteria: build it, run it, and read the code. Write down each failure and the agent's words for it. If every scenario passes, stop: the skill has nothing to fix, and that goes to the maintainer (CP-05).

- [ ] **Step 4: Record the baseline** in the log draft, under Task 1: one line per scenario, giving pass or fail and the failure. No commit; the log is committed in Task 4.

### Task 2: The plugin and the skill (GREEN)

**Files:**
- Create: `plugins/maviray-mapper/.claude-plugin/plugin.json`
- Create: `plugins/maviray-mapper/skills/maviray-mapper/SKILL.md`
- Create, in `plugins/maviray-mapper/skills/maviray-mapper/references/`: `api.md`, `behaviour.md`, `dependency-injection.md`, `installing.md`
- Test bed: `$TB/samples/`, a copy of `template/` named `Samples`

**Interfaces:**
- Consumes: Task 1's test bed and scenarios.
- Produces: the skill at `plugins/maviray-mapper/skills/maviray-mapper/`, which Task 3 hands to the agents.

- [ ] **Step 1: Write the samples first**

Every sample the skill will show is written in `$TB/samples`, from the library's source and tests:
- the profile and `AddMapper` set-up;
- the `MappingConfiguration` route;
- `ForCtorParam`;
- a null-safe `MapFrom` with `!`;
- `ForPath`;
- breaking a cycle;
- a query, materialised and then mapped.

`Program.cs` runs them and checks each result with a plain `if` that throws on a wrong value.
Run: `dotnet run` in `$TB/samples`.
Expected: exit code 0.

- [ ] **Step 2: Write the manifest, `SKILL.md` and the references,** as CP-02 lays them out. No baseline run failed, so the content follows CP-02 and the tables below:
- **The AutoMapper translation table:**
  - `Profile` → `MappingProfile`;
  - `IMapper` → `IObjectMapper`;
  - `MapperConfiguration` → `MappingConfiguration`;
  - `cfg.AddMaps`/`AddProfile` → `FromAssemblies` or the constructor;
  - `services.AddAutoMapper` → `services.AddMapper`.

  It also names what this library doesn't have: `ProjectTo`, `PreserveReferences`, `ForAllMembers`, value resolver classes, and `MaxDepth` on a map.
- **The common-mistakes table:**
  - `?.` in `MapFrom`;
  - `ForMember` on a nested member;
  - raising `MaxDepth` to hide a cycle;
  - `ProjectTo`;
  - registering `MappingConfiguration` yourself;
  - expecting a collection member to be filled in place.

- [ ] **Step 3: Check the samples, the frontmatter and the manifest**

- **Samples:** a script extracts every `csharp` block from the skill's five files, and checks that each block's lines appear in `$TB/samples` in order. Expected: no block missing.
- **The description:** under 1,024 characters, and starting "Use when".
- **The plugin:** run `claude plugin validate plugins/maviray-mapper`. Expected: it passes.
- **Wording:**
  - every line `git grep -n -i "nuget\.org" plugins/` finds is about other packages' source in the package source mapping, never about where Maviray's packages come from.

- [ ] **Step 4: Check the Review Focus content**

- **Markers:** `grep -rn "from 0\." plugins/maviray-mapper` shows each marker of Review Focus 1.
- **Base types:** `behaviour.md` says that a map for a base type is used for derived types, proxies included.
- **The trigger:** the description names DTOs and entity-to-DTO mapping, without needing the library's name.

- [ ] **Step 5: Commit**

`#38 add the maviray-mapper plugin`, staging `plugins/maviray-mapper/`.

### Task 3: The with-skill runs, and closing gaps (GREEN, REFACTOR)

**Files:**
- Modify: the skill's files, if a run fails.

**Interfaces:**
- Consumes: Task 2's skill folder as `<SKILL_DIR>`.

- [ ] **Step 1: Run every scenario with the skill**

Run each scenario twice, in fresh `sonnet` subagents, in `runs/<n>-with-1/` and `runs/<n>-with-2/`.
Expected: every run passes its criteria (CP-11, no harm). Score them as in Task 1.

- [ ] **Step 2: Close each gap**

For a failed run:
- find what the skill was missing or said unclearly;
- fix it, adding the sample first if it is code (Task 2, steps 1 and 3);
- run that scenario twice more.

Expected: both runs pass. A gap still open after two rounds of fixes goes to the log as a finding.

- [ ] **Step 3: Commit,** if the skill changed: `#38 close the gaps the with-skill runs found`.

### Task 4: The rules, the records and the pull request

**Files:**
- Modify: `CONTRIBUTING.md`
- Create: this plan, and `docs/releases/0.4.1/execution-logs/2026-12-03-issue-38-claude-code-plugin.md`
- Modify: `docs/releases/0.4.1/README.md` (the #38 row)

- [ ] **Step 1: `CONTRIBUTING.md` gains CP-06's two rules,** in the section on pull requests:
- a change to the public API or to documented behaviour updates `plugins/maviray-mapper` in the same pull request;
- the whole-branch review checks that the skill still matches.

Commit: `#38 keep the skill in step with the API`.

- [ ] **Step 2: The log and the index row**

- **The log:** the baseline and with-skill results per scenario, each gap and its fix, and any ruling.
- **The #38 row:** `In review, <date>`, with links to the plan and the log.
- **The index's *Layout*:** gains `plans/` and `execution-logs/`.

Run: `dotnet build -c Release`, then `dotnet test -c Release --no-build`.
Expected: 0 warnings; 164 tests pass.
Commit: `#38 record the plan and the log`.

- [ ] **Step 3: Review, push and open the pull request**

Run the whole-branch review, push, and open `#38 add a Claude Code plugin that teaches the library` into `develop`, with `Refs #38`. Expected: *Build and test* passes. #38 is closed by hand after the merge.

## At the release (not part of this branch)

- **On `release/v0.4.1` (CP-07, CP-12):**
  - the README's "Claude Code skills" section;
  - `plugins/` in the repository layout;
  - the status and the roadmap.
- **After the release merges (CP-08):** in `Maviray/claude-plugins`, a pull request into `develop` that adds:
  - the marketplace entry: `git-subdir`, `https://github.com/Maviray/mapper.git`, `plugins/maviray-mapper`, `main`;
  - the broader description, and the README rows.

  Run `claude plugin validate .` before opening it. Once it is on `main`, install the plugin in a scratch folder and check that a mapping request loads the skill.
