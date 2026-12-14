# Claude Code plugin: design

**Status:** approved, then withdrawn, 2026-12-03; reinstated 2026-12-14 (CP-10 to CP-12). Release 0.4.1. Work item: [#38](https://github.com/Maviray/mapper/issues/38).

*2026-12-03: withdrawn. In 13 valid baseline runs (CP-05), no agent failed: each found the README and XML docs packed in the NuGet package, and wrote correct code. The skill had nothing to fix, so the maintainer chose not to build the plugin. The [execution log](../execution-logs/2026-12-03-issue-38-claude-code-plugin.md) has the runs.*

## Intent

Anyone who uses Maviray.Mapper with Claude Code should get correct mapping code the first time. Without help, Claude
guesses from what it knows best, AutoMapper: it writes `Profile`, `IMapper` and `services.AddAutoMapper`, reaches for
`ProjectTo`, and writes `?.` inside `MapFrom`. None of that compiles or exists here. A plugin with one skill teaches
Claude this library's API and the behaviour that surprises people.

The plugin follows the pattern of Maviray's Blazor libraries. Its source lives in this repository, under
`plugins/maviray-mapper/`, so it changes in the same pull request as the API it describes. The public marketplace,
[Maviray/claude-plugins](https://github.com/Maviray/claude-plugins), lists it from this repository's `main` branch,
which is always the latest release.

## Goals, non-goals, anti-goals

- **Goals:**
  - Claude, with the skill, writes code that compiles and maps as intended for the common tasks: installing the
    package, declaring profiles, registering the mapper, mapping, and handling the library's errors.
  - The skill is right for the release on `main`, and stays right because API changes update it in the same pull
    request.
- **Non-goals:**
  - A guide to contributing to the library. That stays in `CONTRIBUTING.md` and `docs/`.
  - Documenting AutoMapper. The skill names only the AutoMapper terms a reader needs translated, and the features this
    library doesn't have.
  - Publishing the package anywhere new. Installation covers the GitHub Packages feed, as `docs/versions-and-packages.md`
    does.
- **Anti-goals.** The work fails, even if every check passes, if:
  - the skill states something the code doesn't do, or a sample doesn't compile;
  - the skill is so long that Claude loads pages it doesn't need for a simple mapping task.

## Constraints

- The skill format: a `SKILL.md` with `name` and `description` frontmatter. The description starts with "Use when",
  says only when to use the skill, and stays under 1,024 characters.
- The plugin passes `claude plugin validate`, and so does the marketplace after its entry is added.
- MIT, like the library. The plugin manifest says so.
- Public: everything in the plugin is readable by anyone.

## Approaches

**Where the plugin's source lives.**

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| **In this repository, listed by the public marketplace** | Changes with the API it describes, and tracks the latest release. Public, like the library | **Chosen** by the maintainer |
| In a separate plugins repository | A second repository to keep in step, so it drifts | Rejected |

**How the skill is built.**

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| A. One self-contained `SKILL.md` | Simplest, but long: every mapping task loads the whole API | Rejected |
| **B. A lean `SKILL.md` plus reference files** | `SKILL.md` carries what must be right every time, and the references hold detail that Claude reads on demand. The shape of `maviray-blazor-components` | **Chosen** by the maintainer |
| C. Two skills, core and dependency injection | Two triggers for one task, and the DI part is two methods | Rejected |

## Decisions

**CP-01 · The plugin.**
- **Folder:** `plugins/maviray-mapper/`, with `.claude-plugin/plugin.json` and `skills/maviray-mapper/`.
- **The manifest:**
  - `name` `maviray-mapper`, `displayName` "Maviray Mapper";
  - `description`: "Teaches Claude to map objects with Maviray.Mapper: profiles, configuration, IObjectMapper,
    the AddMapper registration, and the behaviour and errors to expect.";
  - `author` Maviray, `homepage` and `repository` this repository's URL, `license` `MIT`;
  - `keywords`: `mapper`, `mapping`, `object-mapper`, `dto`, `dotnet`, `dependency-injection`, `maviray`.
- **The skill's name:** `maviray-mapper`, so it is invoked as `/maviray-mapper:maviray-mapper`.

**CP-02 · The skill's shape.**
- **`SKILL.md`** holds what Claude must get right on every mapping task:
  - an overview: what the library is, that its source isn't on disk in a consuming project, and where the installed
    version is: the project's `.csproj`, or `Directory.Packages.props` with central package management (the
    builder's call, after the builder check);
  - installing from the feed, in short, with a pointer to the reference file;
  - the standard set-up: a profile, `AddMapper` or `MappingConfiguration`, `AssertConfigurationIsValid`, and injecting
    `IObjectMapper`;
  - one complete example;
  - a table that translates AutoMapper terms to this library's, and names what this library doesn't have;
  - a table of common mistakes, each with its fix.
- **Reference files,** under `skills/maviray-mapper/references/`, each linked from `SKILL.md` with when to read it:
  - **the API:** every public type and member, with what it does;
  - **behaviour:** conventions, null handling, conversions, collections, mapping onto an existing object, nullable
    structs, convention maps, and the nesting limit;
  - **dependency injection:** both `AddMapper` overloads and their rules;
  - **installing:** the GitHub Packages feed, authentication and package source mapping.

  The builder may merge or split these files, as long as `SKILL.md` stays lean and each file has one subject.

**CP-03 · The description says when, never how.** It triggers on:
- code or a request that involves Maviray.Mapper, `MappingProfile`, `MappingConfiguration`, `IObjectMapper` or
  `AddMapper`;
- mapping between entities, DTOs, view models or records in a project that references the package;
- moving code from AutoMapper to Maviray.Mapper;
- the errors `MappingRecursionException`, "Mapping configuration is invalid" and an `AddMapper`
  `InvalidOperationException`.

**CP-04 · Every statement is checked against the code.**
- **The rule:** each claim is taken from the source and tests of the commit the skill ships with, never from memory
  of AutoMapper.
- **Samples:** every code sample in the skill compiles and behaves as described. The builder proves this once by
  compiling the samples in a scratch consumer project that references the packed packages.
- **Versions:** a feature added, or a behaviour changed, after 0.1.0 is marked with the release that brought it. For
  example, `MaxDepth` is "(from 0.3.0)", and `AddMapper` refusing a configuration the application registered itself is
  "(from 0.4.0)". A project on an older version then knows what differs.

**CP-05 · The skill is tested before and after, as a reference skill.**
- **The setting:**
  - **The project:** a scratch consumer project, with no library source beside it.
  - **The packages:** packed from this repository as `0.5.0-local.N`, into a local folder feed with its own NuGet cache
    folder, so that a test package never shadows a real release (the builder's call, after the builder check).
  - **The runs:** each scenario runs in a fresh subagent, first without the skill (the baseline), then with it. The
    "with" runs read the skill's files as a loaded skill would. Loading the skill from its description is checked when
    the plugin is installed after the marketplace change (CP-08).
  - **Accepted:** the packed README sits in the NuGet cache, where a baseline agent might find it. A consumer has it
    too, so the baseline stays fair.
  - **Installing (scenario 7):** judged by the feed configuration and commands the agent writes. A restore against
    GitHub Packages itself needs a token, so it runs only with the maintainer's agreement.
- **The scenarios:**
  1. Set up mapping in an app with dependency injection: `Order` to `OrderDto`, with a renamed member and an
     ignored one.
  2. Map to a record whose constructor parameter name doesn't match the source member.
  3. Map a member through a nullable navigation, such as the customer's address city.
  4. Map into a nested destination member, such as `dto.Shipping.City`.
  5. Map an entity graph whose children point back to their parent.
  6. Map the results of a database query to DTOs.
  7. Add the package to a project.
- **Pass:** with the skill, the code compiles, uses only this library's API, and maps as asked. Scenario 5 explains
  the cycle and avoids it instead of raising the limit to hide it. Scenario 6 doesn't use `ProjectTo`.
- **The baseline must fail** in at least some scenarios for the skill to earn its place. The log records each
  baseline failure, and the content that fixes it.

*2026-12-14: no baseline run failed, so [CP-11](#cp-11) replaces the pass rule for the reinstated skill.*

**CP-06 · The skill stays in step.**
- **`CONTRIBUTING.md`** gains two rules:
  - a change to the public API or to documented behaviour updates the skill in the same pull request;
  - the whole-branch review of every work item checks that the skill still matches.
- **A consequence:** the marketplace reads `main`, and only a release reaches `main`. A fix to the skill alone
  therefore reaches users with the next release, which also publishes packages.

**CP-07 · The README, on `release/v0.5.0`.**
- **A "Claude Code skills" section,** like Maviray.Blazor's. It says what the plugin teaches, and how to install it
  for a team (through `.claude/settings.json`) or for yourself. It also says that the skill follows `main`.
- **The repository layout** gains `plugins/`.
- **The status and the roadmap** gain 0.5.0.

*2026-12-14: [CP-12](#cp-12) moves this to `release/v0.4.1`.*

**CP-08 · The marketplace.**
- **When:** after release 0.5.0 merges into `main`, so that the entry points at a folder that exists.
- **What changes in [Maviray/claude-plugins](https://github.com/Maviray/claude-plugins):**
  - **`marketplace.json`:** an entry with a `git-subdir` source:
    - `url` `https://github.com/Maviray/mapper.git`;
    - `path` `plugins/maviray-mapper`;
    - `ref` `main`.

    The marketplace's description no longer limits it to the Blazor libraries.
  - **Its README:** the intro covers Maviray's libraries, not only the Blazor ones. The plugins table, the install
    examples, *Contributing* and *License* gain the mapper, as MIT.
- **The flow:** that repository protects `develop` and `main`. So the change goes in a pull request into `develop`,
  then through its usual route into `main` (the builder's call, after the builder check).
- **Validation:**
  - `claude plugin validate .` passes before the pull request opens.
  - Once the entry is on `main`, adding the marketplace and installing the plugin, in a scratch folder, loads the
    skill, and a mapping request triggers it.

*2026-12-14: "release 0.5.0" here is release 0.4.1 ([CP-12](#cp-12)).*

**CP-09 · Tracking and release.**
- **In this repository:**
  - one work item in a new `v0.5.0` milestone, created first;
  - a plan and a log, a pull request into `develop`, and one review of the whole branch.

  This design rides on the item's branch, with the 0.5.0 index. The plan ends at the pull request into `develop`, and
  lists CP-07 and CP-08 as steps for the release.
- **Release 0.5.0:** its contents and timing are the maintainer's call. Whether the three minor findings left from #33
  join it is also the maintainer's call. The packages publish as usual; this work doesn't change their API.
- **The marketplace pull request** follows the release (CP-08).

*2026-12-14: [CP-12](#cp-12) replaces the milestone and the release.*

<a id="cp-10"></a>**CP-10 · Reinstated.** Decided by the maintainer on 2026-12-14.
- **Why:** each Maviray library publishes its skills in the public marketplace, so a project that uses several of them
  installs their knowledge the same way. The skill also loads when someone maps objects, so Claude needn't find the
  README in the NuGet cache first.
- **What the baseline showed:** it found no mistake for the skill to fix. In 13 runs, agents learned the API from the
  packed README and XML docs. The skill's worth is therefore consistency and loading by itself, not a measured fix.

<a id="cp-11"></a>**CP-11 · How the reinstated skill is checked.** This replaces CP-05's rule that the baseline must fail.
- **Accuracy:** every statement comes from the source and the tests (CP-04).
- **Samples:** every code sample compiles and behaves as described in the test bed (CP-04).
- **No harm:** the seven scenarios still pass when the agent reads the skill. Each runs twice.
- **Loading:** once the marketplace entry is on `main` (CP-08), installing the plugin in a scratch consumer project and
  asking for a mapping loads the skill.

<a id="cp-12"></a>**CP-12 · Release 0.4.1.**
- **What it carries:** the plugin, and the three minor findings from #33's review ([#40](https://github.com/Maviray/mapper/issues/40)).
- **Why a patch:** neither changes the public API, so the release is a patch (Semantic Versioning). `develop`'s
  `next-version` stays 0.5.0.
- **Tracking:** the `v0.4.1` milestone, which is the renamed `v0.5.0` milestone. The release folder is
  `docs/releases/0.4.1/`.
- **The README:** CP-07's changes are made on `release/v0.4.1`, and its status and roadmap gain 0.4.1.
- **The marketplace:** CP-08 follows the 0.4.1 release.

*2026-12-14: with `develop`'s `next-version` of 0.5.0, the merge into `main` would release 0.5.0, so `release/v0.4.1`
sets `next-version` to 0.4.1. `develop` returns to 0.5.0 after the back-merge.*

## Left to the builder

- The wording, examples and order inside the skill, within CP-02 to CP-04.
- How the reference files are split (CP-02).
- The scratch project's shape, and how the subagents get the skill for the "with" runs.
- How many runs each scenario gets. Two is enough when both agree.
