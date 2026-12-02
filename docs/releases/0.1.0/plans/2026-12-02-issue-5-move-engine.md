# Issue 5: Move the mapper engine and its tests. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Maviray's in-house mapper engine and its 18 behaviour tests live in this repository under `Maviray.Mapper`, unchanged apart from the namespace, and build and pass under the repository's rules.

**Architecture:** A verbatim copy with one mechanical rewrite: the source namespace becomes `Maviray.Mapper` (`Maviray.Mapper.Internal` for the engine). The tests arrive first and fail; the engine makes them pass. The only relaxation is `<Nullable>disable</Nullable>` in the library project, which issue #7 removes.

**Tech Stack:** .NET 10 SDK (pinned in `global.json`), xUnit v3 on Microsoft.Testing.Platform, AwesomeAssertions 9.6.0 (tests only).

**Spec:** [Mapper port design](../specs/2026-12-02-mapper-port-design.md), decisions MP-01, MP-02, MP-03 step 1, MP-06 (port) and MP-08.

**Before you start:** pull request #8 (the spec, and the `.gitignore` line that un-ignores `docs/releases/`) is merged into `develop`. Cut `feature/5-move-engine` from `develop`. The maintainer gives you the location of the in-house source; below it is `$SOURCE`, the folder that holds the engine's `src` and `tests` project folders, and `$OLD` is the engine's original root namespace, which the maintainer also gives you. Neither is written into this repository.

## Global Constraints

- `net10.0`; the .NET base class library only; no runtime package dependency (MP-01, README dependency policy).
- Public names unchanged: `MappingProfile`, `MappingConfiguration`, `IObjectMapper`, `IMappingExpression<TSource, TDestination>`, `IMemberConfigurationExpression<TSource, TDestination, TMember>`, `ICtorParamConfigurationExpression<TSource>`, `IPathConfigurationExpression<TSource, TDestination, TMember>`, `IMappingOperationOptions`, `ResolutionContext`, `MappingRecursionException` (MP-02).
- Nothing in the repository, its commit messages or its pull request names the application or repository the engine comes from; call it "the in-house engine" (MP-08).
- Warnings stay errors; `<Nullable>disable</Nullable>` is the only relaxation (MP-03).
- Files are UTF-8 without BOM, with LF line endings, like the rest of the repository.
- Commits are signed, staged by path, and their subjects start with `#5`.

## Review Focus

1. **A file changed beyond the namespace.** Expected: a normalised diff against the source is empty for every test file, and shows only the one added doc comment for the engine. Pinned by Task 1 step 3 and Task 2 step 5.
2. **A private name left behind,** in a comment, a string or an exception message. Expected: no match for `$OLD` or the application's name anywhere under `src/` or `tests/`. Pinned by Task 2 step 6.
3. **A test that silently doesn't run,** for example a class that lost `public` or a method that lost `[Fact]`. Expected: the run reports exactly 19 tests, the 18 ported ones plus `ReferencesOnlyAssembliesShippedWithTheDotNetRuntime`. Pinned by Task 2 step 4.
4. **A wider relaxation,** such as `TreatWarningsAsErrors` turned off. Expected: the library project adds only `<Nullable>disable</Nullable>`, and the build reports 0 warnings. Pinned by Task 2 steps 3 and 4.
5. **A package without the engine or its docs.** Expected: `dotnet pack` gives a package with `lib/net10.0/Maviray.Mapper.dll` and `lib/net10.0/Maviray.Mapper.xml`. Pinned by Task 2 step 7.

---

### Task 1: Port the tests

**Files:**
- Modify: `Directory.Packages.props` (the *Test projects only* group)
- Modify: `tests/Maviray.Mapper.Tests/Maviray.Mapper.Tests.csproj`
- Create, in `tests/Maviray.Mapper.Tests/`: `CollectionAndGraphTests.cs`, `ContextTests.cs`, `ConventionMapTests.cs`, `CtorAndRecordMappingTests.cs`, `MemberMappingTests.cs`, `PathMappingTests.cs`, `RecursionGuardTests.cs`, `ValidationTests.cs`

**Interfaces:**
- Consumes: the public API listed in Global Constraints, which doesn't exist yet in this repository.
- Produces: 18 tests in namespace `Maviray.Mapper.Tests`.

- [ ] **Step 1: Add AwesomeAssertions for the test project**

`Directory.Packages.props`: `<PackageVersion Include="AwesomeAssertions" Version="9.6.0" />` in the *Test projects only* group. Test project: `<PackageReference Include="AwesomeAssertions" />` beside the other package references.

- [ ] **Step 2: Copy the eight test files, rewriting only the namespace**

The source's smoke test and dependency test stay behind (MP-06).

```bash
for name in CollectionAndGraph Context ConventionMap CtorAndRecordMapping MemberMapping PathMapping RecursionGuard Validation; do
  sed -e 's/\r$//' -e "s/$OLD/Maviray.Mapper/g" "$SOURCE/tests/$OLD.Tests/${name}Tests.cs" \
    > "tests/Maviray.Mapper.Tests/${name}Tests.cs"
done
```

- [ ] **Step 3: Check that the copies are the source, namespace apart**

```bash
for f in tests/Maviray.Mapper.Tests/*Tests.cs; do
  src="$SOURCE/tests/$OLD.Tests/$(basename "$f")"
  [ -f "$src" ] || continue   # LibraryAssemblyTests.cs belongs to this repository
  diff <(sed -e 's/\r$//' -e "s/$OLD/Maviray.Mapper/g" "$src") "$f" > /dev/null || echo "DIFFERS $f"
done
grep -c '\[Fact\]' tests/Maviray.Mapper.Tests/*Tests.cs
```

Expected: no `DIFFERS` line. The `[Fact]` counts total 19: 18 ported plus 1 in `LibraryAssemblyTests.cs`. The ported files keep their `using Xunit;`; it duplicates the project's global using without a warning.

- [ ] **Step 4: Build, to see the tests fail**

Run: `dotnet build -c Release`
Expected: FAIL with `CS0246` for `MappingProfile`, `IObjectMapper` and `MappingConfiguration`.

- [ ] **Step 5: Commit**

```bash
git add Directory.Packages.props tests/Maviray.Mapper.Tests/
git commit -m "#5 port the in-house mapper tests" -m "The 18 behaviour tests of the in-house engine, line for line apart from the namespace, with AwesomeAssertions for the test project only. They fail until the engine arrives."
```

### Task 2: Move the engine

**Files:**
- Create: the 10 public-API files in `src/Maviray.Mapper/` and the 21 engine files in `src/Maviray.Mapper/Internal/`, named as in the source
- Modify: `src/Maviray.Mapper/Maviray.Mapper.csproj`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (one doc comment)

**Interfaces:**
- Consumes: Task 1's tests.
- Produces: the public API in Global Constraints, in namespace `Maviray.Mapper`; the engine in `Maviray.Mapper.Internal`. Issues #6 and #7 build on both.

- [ ] **Step 1: Copy the 31 source files, rewriting only the namespace**

```bash
(cd "$SOURCE/src/$OLD" && find . -name '*.cs' -not -path './bin/*' -not -path './obj/*') | while read -r f; do
  mkdir -p "src/Maviray.Mapper/$(dirname "$f")"
  sed -e 's/\r$//' -e "s/$OLD/Maviray.Mapper/g" "$SOURCE/src/$OLD/$f" > "src/Maviray.Mapper/$f"
done
find src/Maviray.Mapper -name '*.cs' -not -path '*/obj/*' | wc -l
```

Expected: `31`.

- [ ] **Step 2: Document `MappingConfiguration.FromProfileCollection`**

Add, on the line above it: `/// <summary>Builds a configuration from the supplied profiles.</summary>`, the summary the two constructors already use.

- [ ] **Step 3: Relax nullable for the library project, and nothing else**

In `src/Maviray.Mapper/Maviray.Mapper.csproj`, a new property group:

```xml
  <PropertyGroup>
    <!-- The in-house engine has no nullable annotations yet. Issue #7 adds them and removes this line (MP-03). -->
    <Nullable>disable</Nullable>
  </PropertyGroup>
```

- [ ] **Step 4: Build and run the tests**

Run: `dotnet build -c Release && dotnet test -c Release --no-build`
Expected: `0 Warning(s)`, `0 Error(s)`; `total: 19`, `failed: 0`, `succeeded: 19`.

- [ ] **Step 5: Check that the engine is the source, namespace and doc comment apart**

```bash
(cd "$SOURCE/src/$OLD" && find . -name '*.cs' -not -path './bin/*' -not -path './obj/*') | while read -r f; do
  diff <(sed -e 's/\r$//' -e "s/$OLD/Maviray.Mapper/g" "$SOURCE/src/$OLD/$f") "src/Maviray.Mapper/$f" > /dev/null || echo "DIFFERS $f"
done
```

Expected: exactly one line, `DIFFERS ./MappingConfiguration.cs`, and its diff is the one added `/// <summary>` line.

- [ ] **Step 6: Check that nothing private is left**

Run: `grep -rniE "$OLD|<application name>" src tests --include='*.cs' --include='*.csproj'`, with the application's name from the maintainer.
Expected: no output.

- [ ] **Step 7: Pack, to see the engine and its docs in the package**

Run, with `$PACK` a temporary folder outside the repository:
`dotnet pack src/Maviray.Mapper -c Release -o "$PACK" && python -I -c "import sys, zipfile; print('\n'.join(zipfile.ZipFile(sys.argv[1]).namelist()))" "$PACK/Maviray.Mapper.0.0.0-dev.nupkg" | grep -E 'Maviray\.Mapper\.(dll|xml)$'`
Expected: `lib/net10.0/Maviray.Mapper.dll` and `lib/net10.0/Maviray.Mapper.xml`.

- [ ] **Step 8: Commit**

```bash
git add src/Maviray.Mapper/
git commit -m "#5 move the in-house mapper engine" -m "The engine's 31 files, verbatim apart from the namespace (Maviray.Mapper, Maviray.Mapper.Internal) and a missing doc comment on MappingConfiguration.FromProfileCollection. Nullable is disabled for the library project until #7 annotates it; warnings stay errors."
```

### Task 3: Record the work and open the pull request

**Files:**
- Create: `docs/releases/0.1.0/plans/2026-12-02-issue-5-move-engine.md` (this plan)
- Create: `docs/releases/0.1.0/execution-logs/2026-12-02-issue-5-move-engine.md`
- Modify: `docs/releases/0.1.0/README.md` (the #5 row and *Layout*)

- [ ] **Step 1: Write the execution log**

What was done, the outputs of Task 1 step 3 and Task 2 steps 4 to 7, and anything that went differently from this plan. Dated the day the work was done; named as the plan is.

- [ ] **Step 2: Update the release index**

Row #5: `In review, <date>. Plan: [issue 5](plans/2026-12-02-issue-5-move-engine.md). Log: [issue 5](execution-logs/<log file>)`. *Layout* gains `plans/` and `execution-logs/`, one line each.

- [ ] **Step 3: Commit, push and open the pull request**

```bash
git add docs/releases/0.1.0/
git commit -m "#5 record the plan and execution log"
git push -u origin feature/5-move-engine
gh pr create --base develop --title "#5 move the mapper engine and its tests" --body "<what moved, the checks and their results, Refs #5>"
```

Expected: the *Build and test* check passes. The maintainer merges; `develop` isn't the default branch, so `Closes` keywords don't fire, and #5 is closed by hand after the merge.
