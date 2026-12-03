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
