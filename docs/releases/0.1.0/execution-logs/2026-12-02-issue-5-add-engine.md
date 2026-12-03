# Issue 5: Add the mapper engine and its tests. Execution log

**Date:** 2026-12-02. **Plan:** [issue 5](../plans/2026-12-02-issue-5-add-engine.md). **Branch:** cut from `develop` at 41f1057.

## Task 1: Add the tests (3e669b1)

- AwesomeAssertions 9.6.0 added to `Directory.Packages.props` and referenced by the test project.
- Eight test files added, with LF line endings. `[Fact]` count: 19 (18 behaviour tests, 1 in `LibraryAssemblyTests.cs`).
- **Red build:** `dotnet build -c Release` failed with 18 errors, all `CS0246` for `MappingProfile` and `IObjectMapper`. The plan also expected `MappingConfiguration`; the compiler stops at the first two missing types, so the cause is the same.

## Task 2: Add the engine (4b98616)

- The plan said 31 `.cs` files, 21 of them internal. The engine has 30 `.cs` files (10 public, 20 internal) and a project file, which together are the spec's "31 files". All 30 were added.
- `MappingConfiguration.FromProfileCollection` gained `/// <summary>Builds a configuration from the supplied profiles.</summary>`.
- `src/Maviray.Mapper/Maviray.Mapper.csproj` gained one property group: `<Nullable>disable</Nullable>`, with a comment naming #7.
- **Build:** 0 warnings, 0 errors. **Tests:** total 19, failed 0, succeeded 19.
- **Package:** `dotnet pack` gives `Maviray.Mapper.0.0.0-dev.nupkg` with `lib/net10.0/Maviray.Mapper.dll` and `lib/net10.0/Maviray.Mapper.xml`.

## Task 3: Record the work and open the pull request

- The whole-branch review ran before the push, so the pull request opened already reviewed.

## Review

A fresh reviewer read the whole branch, 41f1057..4b98616. It found no critical or important issue, and confirmed each check in the plan's review focus: 19 tests run, `<Nullable>disable</Nullable>` is the only relaxation, the one added doc comment is in place, and the package holds the dll and its XML docs.

It also found defects in the engine. Each was reproduced. They are left unchanged here (MP-01) and go to the maintainer (MP-07):

1. A `MapFrom` selector with a member chain inside a nested lambda, such as `s => s.Lines.Select(l => l.Product.Name).ToList()`, throws `InvalidOperationException` when the configuration is built.
2. The null-safe rewrite discards an explicit fallback: `s => s.Address == null ? "n/a" : s.Address.City` gives `null`, not `"n/a"`.
3. Mapping a collection onto an existing collection returns a new collection and leaves the existing one unchanged.
4. `ForMember(d => d.Inner.Name, …)` configures the root member `Name`, not `Inner.Name`.
5. `MappingConfiguration.FromAssemblies` throws when the assembly contains an open generic profile such as `class P<T> : MappingProfile`.

Minor, also left for later: the `IObjectMapper` summary says it is "the type consumers resolve from DI", although the library registers nothing (to reword in #7), and the `MappingRecursionException` message is ungrammatical (a change to the message is the maintainer's call).
