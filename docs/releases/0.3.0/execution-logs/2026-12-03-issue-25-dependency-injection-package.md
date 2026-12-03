# Issue 25: Add a dependency-injection package. Execution log

**Date:** 2026-12-03. **Plan:** [issue 25](../plans/2026-12-03-issue-25-dependency-injection-package.md). **Branch:** `feature/25-dependency-injection-package`, cut from `develop` at f92d540, after #24 merged in #26. **Spec:** [depth limit and dependency injection](../specs/2026-12-03-depth-limit-and-dependency-injection-design.md), decisions DI-01 to DI-05.

The suite had 136 tests before the work, and the solution built with 0 warnings.

## Task 1: The package and `AddMapper(params Assembly[])`, DI-01 to DI-04 (f1833b4, 03c544c)

- **Projects.** The library project and the test project were added to the solution with no code, and the build stayed at 0 warnings.
  - `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0 sits in a new "Libraries" group of `Directory.Packages.props`.
  - The test project adds `Microsoft.Extensions.DependencyInjection` 10.0.0.
- **Failing build.** The ten tests didn't compile: CS1061 for `AddMapper`, and CS0246 for `MapperServiceCollectionExtensions`.
- **The change:** `AddMapper(params Assembly[])` checks its arguments and refuses a second registration. It then checks for a profile type, using the rule `FromAssemblies` applies through public reflection, builds the configuration with `FromAssemblies`, checks it, and registers both singletons.
- **Result:** 0 warnings, and the suite passes (146).

## Task 2: `AddMapper(MappingConfiguration)`, DI-02 and DI-03 (63c83a6)

- **Failing build.** The four tests didn't compile (CS1503).
- **The change:** the overload registers the configuration as given. Its docs say to set `MaxDepth` before the call.
- **Result:** 0 warnings, and the suite passes (150).

## Task 3: `docs/versions-and-packages.md`, DI-05 (600386b)

- A new section lists the two packages, what each depends on, and that one run publishes both with one version.
- **Packing check:** `dotnet pack` made exactly two packages. The DI package depends on `Maviray.Mapper` of the same version or later, and on `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0 or later. It carries its DLL, its XML docs and the README.

## Rulings

- **Task 1, a `cref` to the overload Task 2 adds:** it can't resolve until Task 2, so it was plain text in Task 1 and became a `cref` again in Task 2. Cost if wrong: none.

## Left for the release branch

- **The README part of DI-05,** which covers getting started, the architecture, the repository layout and the dependency policy, changes on `release/v0.3.0`.

## Review

A fresh reviewer read the branch, f92d540..b7f2d08, and found no critical issue. Its verdict: ready with fixes.

**What it checked:**
- It replayed the CI sequence and packed both packages: the dependency ranges, the docs, the embedded PDB and Source Link.
- It probed with assemblies built in memory, and with keyed, scoped and factory registrations.
- It confirmed that a failed `AddMapper` leaves the collection untouched, and that each Review Focus line holds.

**Fixed on this branch (c9aa6c6):**

1. **Three of the four parts of the "no profile" rule had no test.** Weakening the rule to "derives from `MappingProfile`" passed every DI test, and would register a mapper with no maps.
   - **Tests:** four now pin the rule:
     - the core assembly, which holds only the abstract `MappingProfile`;
     - in-memory assemblies holding only an abstract profile, an open generic profile, or a profile without a parameterless constructor.

     All four failed under the weakened rule and pass with the real one. The suite has 154 tests.
   - **The copy:** a comment on the core's `IsProfileType` points at the DI package's copy of the rule.

**Left for later, as minor:**
- A `MappingConfiguration` the application registered itself is shadowed by the one `AddMapper` registers.
- The docs don't say that a profile constructor's exception comes through unwrapped.
- "Call AddMapper once." misleads when the application registered its own `IObjectMapper`.
- The "no profile" message doesn't name the assemblies it scanned.
- No test for the null `services` check of `AddMapper(configuration)`.
- The publish workflow's first comment still says one package.

**Rulings on what the reviewer set aside:**
- These stand, as DI-01 and DI-02 decided: a profile with zero maps passes the check, the `>=` range, and the name `AddMapper`.
- These stand because they mirror `FromAssemblies`: nulls, load failures and a repeated assembly.
- The README's dependency policy must change on `release/v0.3.0` before anything is published, because the DI package ships the root README.
