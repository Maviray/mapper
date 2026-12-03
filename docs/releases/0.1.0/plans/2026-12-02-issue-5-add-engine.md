# Issue 5: Add the mapper engine and its tests. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the mapper engine and its 18 behaviour tests are in this repository under `Maviray.Mapper`, and build and pass under the repository's rules.

**Architecture:** The tests arrive first and fail; the engine makes them pass. The public API is in `Maviray.Mapper` and the engine in `Maviray.Mapper.Internal`. The only relaxation is `<Nullable>disable</Nullable>` in the library project, which issue #7 removes.

**Tech Stack:** .NET 10 SDK (pinned in `global.json`), xUnit v3 on Microsoft.Testing.Platform, AwesomeAssertions 9.6.0 (tests only).

**Spec:** [Mapper engine design](../specs/2026-12-02-mapper-engine-design.md), decisions MP-01, MP-02, MP-03 step 1, MP-06 and MP-08.

**Before you start:** pull request #8 (the spec, and the `.gitignore` line that un-ignores `docs/releases/`) is merged into `develop`. Cut the branch for #5 from `develop`.

## Global Constraints

- `net10.0`; the .NET base class library only; no runtime package dependency (MP-01, README dependency policy).
- Public names: `MappingProfile`, `MappingConfiguration`, `IObjectMapper`, `IMappingExpression<TSource, TDestination>`, `IMemberConfigurationExpression<TSource, TDestination, TMember>`, `ICtorParamConfigurationExpression<TSource>`, `IPathConfigurationExpression<TSource, TDestination, TMember>`, `IMappingOperationOptions`, `ResolutionContext`, `MappingRecursionException` (MP-02).
- Warnings stay errors; `<Nullable>disable</Nullable>` is the only relaxation (MP-03).
- Files are UTF-8 without BOM, with LF line endings, like the rest of the repository.
- Commits are signed, staged by path, and their subjects start with `#5`.

## Review Focus

1. **A test that silently doesn't run,** for example a class that lost `public` or a method that lost `[Fact]`. Expected: the run reports exactly 19 tests, the 18 behaviour tests plus `ReferencesOnlyAssembliesShippedWithTheDotNetRuntime`. Pinned by Task 2 step 4.
2. **A wider relaxation,** such as `TreatWarningsAsErrors` turned off. Expected: the library project adds only `<Nullable>disable</Nullable>`, and the build reports 0 warnings. Pinned by Task 2 steps 3 and 4.
3. **A public member without docs.** Expected: the build reports no missing XML doc comment; `MappingConfiguration.FromProfileCollection` gets one in Task 2 step 2.
4. **A package without the engine or its docs.** Expected: `dotnet pack` gives a package with `lib/net10.0/Maviray.Mapper.dll` and `lib/net10.0/Maviray.Mapper.xml`. Pinned by Task 2 step 5.

---

### Task 1: Add the tests

**Files:**
- Modify: `Directory.Packages.props` (the *Test projects only* group)
- Modify: `tests/Maviray.Mapper.Tests/Maviray.Mapper.Tests.csproj`
- Create, in `tests/Maviray.Mapper.Tests/`: `CollectionAndGraphTests.cs`, `ContextTests.cs`, `ConventionMapTests.cs`, `CtorAndRecordMappingTests.cs`, `MemberMappingTests.cs`, `PathMappingTests.cs`, `RecursionGuardTests.cs`, `ValidationTests.cs`

**Interfaces:**
- Consumes: the public API listed in Global Constraints, which doesn't exist yet in this repository.
- Produces: 18 tests in namespace `Maviray.Mapper.Tests`.

- [ ] **Step 1: Add AwesomeAssertions for the test project**

`Directory.Packages.props`: `<PackageVersion Include="AwesomeAssertions" Version="9.6.0" />` in the *Test projects only* group. Test project: `<PackageReference Include="AwesomeAssertions" />` beside the other package references.

- [ ] **Step 2: Add the eight test files, in namespace `Maviray.Mapper.Tests`**

The suite's smoke test and dependency test are left out (MP-06).

- [ ] **Step 3: Count the tests**

Run: `grep -c '\[Fact\]' tests/Maviray.Mapper.Tests/*Tests.cs`
Expected: the counts total 19: 18 behaviour tests plus 1 in `LibraryAssemblyTests.cs`. The new files keep their `using Xunit;`; it duplicates the project's global using without a warning.

- [ ] **Step 4: Build, to see the tests fail**

Run: `dotnet build -c Release`
Expected: FAIL with `CS0246` for `MappingProfile`, `IObjectMapper` and `MappingConfiguration`.

- [ ] **Step 5: Commit**

```bash
git add Directory.Packages.props tests/Maviray.Mapper.Tests/
git commit -m "#5 add the mapper tests" -m "The engine's 18 behaviour tests, with AwesomeAssertions for the test project only. They fail until the engine arrives."
```

### Task 2: Add the engine

**Files:**
- Create: the 10 public-API files in `src/Maviray.Mapper/` and the 21 engine files in `src/Maviray.Mapper/Internal/`
- Modify: `src/Maviray.Mapper/Maviray.Mapper.csproj`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (one doc comment)

**Interfaces:**
- Consumes: Task 1's tests.
- Produces: the public API in Global Constraints, in namespace `Maviray.Mapper`; the engine in `Maviray.Mapper.Internal`. Issues #6 and #7 build on both.

- [ ] **Step 1: Add the engine's files**

Run: `find src/Maviray.Mapper -name '*.cs' -not -path '*/obj/*' | wc -l`
Expected: `31`.

- [ ] **Step 2: Document `MappingConfiguration.FromProfileCollection`**

Add, on the line above it: `/// <summary>Builds a configuration from the supplied profiles.</summary>`, the summary the two constructors already use.

- [ ] **Step 3: Relax nullable for the library project, and nothing else**

In `src/Maviray.Mapper/Maviray.Mapper.csproj`, a new property group:

```xml
  <PropertyGroup>
    <!-- The engine has no nullable annotations yet. Issue #7 adds them and removes this line (MP-03). -->
    <Nullable>disable</Nullable>
  </PropertyGroup>
```

- [ ] **Step 4: Build and run the tests**

Run: `dotnet build -c Release && dotnet test -c Release --no-build`
Expected: `0 Warning(s)`, `0 Error(s)`; `total: 19`, `failed: 0`, `succeeded: 19`.

- [ ] **Step 5: Pack, to see the engine and its docs in the package**

Run, with `$PACK` a temporary folder outside the repository:
`dotnet pack src/Maviray.Mapper -c Release -o "$PACK" && python -I -c "import sys, zipfile; print('\n'.join(zipfile.ZipFile(sys.argv[1]).namelist()))" "$PACK/Maviray.Mapper.0.0.0-dev.nupkg" | grep -E 'Maviray\.Mapper\.(dll|xml)$'`
Expected: `lib/net10.0/Maviray.Mapper.dll` and `lib/net10.0/Maviray.Mapper.xml`.

- [ ] **Step 6: Commit**

```bash
git add src/Maviray.Mapper/
git commit -m "#5 add the mapper engine" -m "The engine's 31 files, in namespaces Maviray.Mapper and Maviray.Mapper.Internal, with a missing doc comment added on MappingConfiguration.FromProfileCollection. Nullable is disabled for the library project until #7 annotates it; warnings stay errors."
```

### Task 3: Record the work and open the pull request

**Files:**
- Create: `docs/releases/0.1.0/plans/2026-12-02-issue-5-add-engine.md` (this plan)
- Create: `docs/releases/0.1.0/execution-logs/2026-12-02-issue-5-add-engine.md`
- Modify: `docs/releases/0.1.0/README.md` (the #5 row and *Layout*)

- [ ] **Step 1: Write the execution log**

What was done, the outputs of Task 1 step 3 and Task 2 steps 4 and 5, and anything that went differently from this plan. Dated the day the work was done; named as the plan is.

- [ ] **Step 2: Update the release index**

Row #5: `In review, <date>. Plan: [issue 5](plans/2026-12-02-issue-5-add-engine.md). Log: [issue 5](execution-logs/<log file>)`. *Layout* gains `plans/` and `execution-logs/`, one line each.

- [ ] **Step 3: Commit, push and open the pull request**

```bash
git add docs/releases/0.1.0/
git commit -m "#5 record the plan and execution log"
git push -u origin <branch>
gh pr create --base develop --title "#5 add the mapper engine and its tests" --body "<what was added, the checks and their results, Refs #5>"
```

Expected: the *Build and test* check passes. The maintainer merges; `develop` isn't the default branch, so `Closes` keywords don't fire, and #5 is closed by hand after the merge.
