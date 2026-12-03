# Mapper port: design

**Status:** approved, 2026-12-02; amended 2026-12-02 with MP-13, MP-14 and MP-15. Release 0.1.0. Work items: [#5](https://github.com/Maviray/mapper/issues/5), [#6](https://github.com/Maviray/mapper/issues/6), [#7](https://github.com/Maviray/mapper/issues/7) and [#12](https://github.com/Maviray/mapper/issues/12).

## Intent

Maviray.Mapper is meant for any .NET project that needs object mapping, and we expect it to be widely used. Its engine already exists: Maviray's in-house mapper, about 1,800 lines in 31 files, with a suite of 20 tests. This release moves that engine into this repository unchanged in behaviour, and brings it up to the standard of a public package:

- it builds under this repository's rules with no exceptions: nullable reference types, XML docs on every public member, and the recommended analyzers as errors;
- its nullable annotations tell callers the truth, so mapping a non-null object needs no `!` and no null check;
- every feature the [README](../../../../README.md) lists has a test.

API improvements, such as a dependency-injection package and a configurable recursion limit, come in later 0.x releases, informed by real use. Before 1.0 a release may still change the public API.

**Gate** (MP-12): `Maviray.Mapper 0.1.0` is published, and on its release commit:
- every feature in the README's *What it covers* list has at least one test, and all tests pass;
- the library builds with no warnings and no relaxed setting;
- the README's usage sample is copied from a test that compiles and passes.

## Goals, non-goals, anti-goals

**Goals**

1. The in-house engine's behaviour, unchanged: the same input gives the same output or the same exception.
2. The library builds under `src/Directory.Build.props` as it is, with no project-level relaxation.
3. Callers that map a non-null object get a non-null result without `!`.
4. Each feature the README claims is pinned by a test.

**Non-goals for 0.1.0**

- New features: a dependency-injection package, a configurable recursion limit, preserving references in cyclic graphs, `IQueryable` projection.
- Renaming public types or members.
- Performance work and benchmarks.
- Publishing to nuget.org. 0.1.0 goes to the Maviray feed on GitHub Packages, as 0.0.1 did.
- Trimming, Native AOT and source generation.

**Anti-goals.** This work fails, even if every test passes, if:

- behaviour changes without a test that shows it and a pull request that says so;
- a caller has to write `!` or a null check after mapping a non-null source;
- a test from the in-house suite is weakened so that it passes;
- anything in this repository (code, comments, commit messages, docs) names the private application or repository the engine comes from;
- the library gains a runtime package dependency.

## Constraints

- `net10.0`, the .NET base class library only, and not trimming- or AOT-safe, as the README's dependency policy says.
- One type per file, no partial classes, XML docs on every public member.
- Synthetic test data only. Signed commits. Every pull request passes *Build and test*.
- The source engine's location is internal. The builder gets it from the maintainer, and it is not recorded here.

## Approaches considered

**How much changes in 0.1.0.**

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| **A. Move the engine as it is, then harden it** | Fast and checkable: behaviour is pinned by tests before anything is touched. API improvements wait for real use | **Chosen** |
| B. Move it and redesign the public API first | 0.1.0 is closer to 1.0. But the API would be designed before anyone has used it, and nothing pins the old behaviour while it changes | Rejected |
| C. Rename the public types after AutoMapper's (`Profile`, `IMapper`, `MapperConfiguration`) | Switching from AutoMapper is mostly a `using` change. But it ties the API to another library's design, invites confusion with it, and promises features this mapper doesn't have, such as `ProjectTo` | Rejected |

**The order of the work.**

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| A. Annotate while moving, in one step | One pull request. But the riskiest edit, the annotation of the engine, would happen with only the 20 existing tests to catch a slip | Rejected |
| **B. Move verbatim, pin every feature with tests, then annotate** | Three pull requests. The annotation runs with every documented behaviour pinned, and the tests written in step 2 describe the original engine, not a changed one | **Chosen** (MP-03) |

## Decisions

**MP-01 · The engine moves unchanged.** Every type, member and behaviour of the in-house engine is kept. Only the namespaces change, to `Maviray.Mapper` for the public API and `Maviray.Mapper.Internal` for the engine. The single exception in the move is a missing XML doc comment on `MappingConfiguration.FromProfileCollection`, which is added.

**MP-02 · The public names stay.** `MappingProfile`, `MappingConfiguration`, `IObjectMapper`, `IMappingExpression<TSource, TDestination>`, `IMemberConfigurationExpression<TSource, TDestination, TMember>`, `ICtorParamConfigurationExpression<TSource>`, `IPathConfigurationExpression<TSource, TDestination, TMember>`, `IMappingOperationOptions`, `ResolutionContext` and `MappingRecursionException`.

**MP-03 · Three work items, in this order,** each its own pull request into `develop`:

1. **Move the engine and its tests.** The engine is copied verbatim apart from MP-01. Because it is written without nullable annotations, `src/Maviray.Mapper/Maviray.Mapper.csproj` sets `<Nullable>disable</Nullable>` for now, with a comment that names work item 3. That is the only relaxation: warnings stay errors, and the analyzers find nothing else in the engine. The tests are ported first and fail until the engine arrives.
2. **Test every documented feature** (MP-06), against the verbatim engine.
3. **Annotate for nullable reference types** (MP-04 and MP-05) and remove the relaxation from step 1. Where the new annotations raise a warning in a test, the test gets an annotation-only edit, such as a `!` or a nullable cast. What a test asserts never changes.

`develop` builds a beta between the steps, which publishes nothing.

*2026-12-03: MP-15 added a fourth work item, [#12](https://github.com/Maviray/mapper/issues/12), after these three.*

**MP-04 · The public API's null contract describes what the engine does.**

- A null source maps to the destination passed in, or to `default` when none is passed. So every `IObjectMapper.Map` overload returns `TDestination?` (`object?` for the non-generic one), marked `[return: NotNullIfNotNull(nameof(source))]`. The two overloads that map onto an existing object are also marked `[return: NotNullIfNotNull(nameof(destination))]`. A caller who passes a non-null source gets a non-null result.
- Sources are `object?` in the overloads that take `object`. The generic `TSource` already admits null.
- Value resolvers may return null: `MapFrom(Func<TSource, object?>)` and `MapFrom(Func<TSource, ResolutionContext, object?>)`, on members, constructor parameters and paths.
- Per-call values may be null: `IMappingOperationOptions.Items` and `ResolutionContext.Items` are `IDictionary<string, object?>`. ASP.NET Core's `HttpContext.Items` makes the same choice for its values.
- Configuration inputs are non-nullable: profiles, assemblies, delegates and expressions. Where the engine tolerates a null input today, such as a null profile in the list, it keeps tolerating it. Only the annotation says not to pass one.
- `ConvertUsing` and `ConstructUsing` keep `Func<TSource, TDestination>`.

**MP-05 · The engine's own annotations** are the builder's: whatever states each internal value honestly, with `!` only where the engine has just established that the value isn't null.

**MP-06 · The tests.**

- **Port** the 18 behaviour tests line for line, apart from the namespace. Two tests stay behind: a smoke test that asserts nothing, and a dependency test that `LibraryAssemblyTests.ReferencesOnlyAssembliesShippedWithTheDotNetRuntime` already covers.
- **Assertions:** the tests use AwesomeAssertions (Apache-2.0), added to `Directory.Packages.props` for the test project only, so that the ported tests stay line for line. New tests use it too.
- **Add** a test for each of these, none of which the in-house suite covers:
  - `MappingConfiguration.FromAssemblies` finds non-abstract profiles that have a public parameterless constructor, and skips the others; `FromProfileCollection` takes profiles directly;
  - `MapFrom` on a member is null-safe: `src => src.Address!.City` gives `null` when `Address` is null;
  - `ForPath` with `Ignore` and with `Condition`;
  - `ConvertUsing`;
  - arrays, as the destination and as the source;
  - mapping onto an existing object: its members are overwritten, the same object is returned, and a null source returns it unchanged;
  - the non-generic `Map(object, Type, Type)`;
  - `Items` reach a resolver on a nested object and on the elements of a collection;
  - the context-aware `MapFrom` on `ForCtorParam` and on `ForPath`;
  - `AssertConfigurationIsValid` reports a `ForCtorParam` that names no constructor parameter;
  - a map declared for a base class or an interface is used for a derived type;
  - scalar conversions: nullable values, enums from numbers and from text (ignoring case), `Guid` from text, values to text in the invariant culture, and `IConvertible` pairs;
  - `Map` of a null source returns `null`, or `default` for a value type;
  - an acyclic graph nested deeper than the limit throws `MappingRecursionException` with `MaxDepth` 10. That pins the limit, which the README will state (MP-09).
- The test methods keep the in-house suite's style: sentence names with underscores, and fixture types nested in the test class.

**MP-07 · A test that finds a defect.** If a test from MP-06 shows the engine doing something other than what the README says, the builder stops and reports the failing test to the maintainer. The maintainer decides: fix it in 0.1.0, in its own commit with the test and a line in the pull request, or keep the behaviour, pin it as it is, and correct the README. Nothing is fixed silently.

**MP-08 · Nothing private reaches this repository.** Comments in the moved code that refer to the application it came from are reworded, or removed when they say nothing without it. Commit messages and pull requests call the source "the in-house engine".

**MP-09 · The README at release.** On `release/v0.1.0`, the README refresh:
- replaces *Planned API* with *Usage*, whose sample is copied from a test (MP-12);
- updates the status: 0.1.0 is the first release with features;
- states the nesting limit of 10 levels in *Not in scope*;
- notes that a `MapFrom` expression over a nullable member uses `!` (`src => src.Address!.City`), because expression trees can't hold `?.`, and that the mapper makes the chain null-safe anyway;
- corrects every other statement a test in MP-06 showed to be wrong (MP-07);
- describes the engine as reading and writing members through reflection, not "compiled member access". Only `MapFrom` selectors are compiled. The review of #5 found this.

**MP-10 · Tracking.** Each work item in MP-03 is a GitHub issue in a `v0.1.0` milestone, with its plan under `plans/` and its log under `execution-logs/`.

**MP-11 · Versions.** `next-version` is already `0.1.0`. The release follows the 0.0.1 flow: `release/v0.1.0` from `develop`, a pull request into `main` merged with a merge commit, then a back-merge and `next-version` raised to `0.2.0`.

**MP-12 · The gate** is the one in *Intent*.

**MP-13 · The defects found in the move are fixed in 0.1.0.** This is the maintainer's ruling under MP-07, made on 2026-12-02, on the five defects that the review of #5 found in the in-house engine. Each fix lands in #6, in its own commit, after a test that fails without it.

1. **A lambda inside a selector guards its own chains.** In `s => s.Lines.Select(l => l.Product.Name)`, a null link inside the inner lambda gives the default of that lambda's result type, for that call only.
2. **Explicit fallbacks are kept.** Each branch of a conditional, each operand of `??`, and the right operand of `&&` and `||` guard their own chains, and a null link gives the default of that operand's type. So `s => s.Address == null ? "n/a" : s.Address.City` and `s => s.Address!.City ?? "n/a"` both give `"n/a"` when `Address` is null. A chain anywhere else in a selector still makes the whole selector `null`, as before.
3. **Mapping onto an existing collection fills it.** When the destination passed to `Map` implements `ICollection<T>` of the destination's element type, isn't an array, and isn't read-only, it is cleared, filled with the mapped elements, and returned. Any other destination gets a new collection, as before. The collection members of a mapped object are still replaced, not filled, because the engine maps members without their current value.
4. **`ForMember` takes only a member of the destination itself.** `ForMember(d => d.Inner.Name, …)` throws an `ArgumentException` that names `ForPath`. Today it silently configures `Name` instead.
5. **`FromAssemblies` skips open generic profile types,** as it skips abstract ones.

**MP-14 · The recursion exception's message is corrected in 0.1.0.** This is the maintainer's ruling under MP-07, made on 2026-12-02, on a defect the review of #5 found: the second sentence of the `MappingRecursionException` message wasn't grammatical. The fix lands in #7, in its own commit with a test that pins the full message:

> Mapping exceeded the maximum recursion depth of {maxDepth} while mapping '{sourceType}' to '{destinationType}'. The object graph most likely contains a reference cycle, which this mapper can't map.

*2026-12-03: [NL-03](../../0.3.0/specs/2026-12-03-depth-limit-and-dependency-injection-design.md) replaces this message from 0.3.0, adding how to raise the limit.*

**MP-15 · A nullable struct destination maps as its struct.** This is the maintainer's ruling under MP-07, made on 2026-12-02, on a defect the review of #7 found.

- **Before the fix:** a non-null source mapped to `T?`, where `T` is a struct, comes back with every member at its default, and no exception is thrown. This happens both at the top level (`Map<PointDto?>(point)`) and for a `PointDto?` member. The engine finds no map for the `T?` pair, so it builds a convention map for `Nullable<T>` and calls `Nullable<T>`'s constructor with `default(T)`. So the map declared for `T` is never used. Mapping onto an existing `T?` returns it unchanged.
- **From 0.1.0:**
  - A non-null source maps to `T?` exactly as it maps to `T`: through `T`'s registered map, a convention map or a scalar conversion. The result is that value, as a `T?`.
  - A map registered for the `T?` pair itself still comes first.
  - A null source still gives `null`, or the destination passed in.
  - Mapping onto an existing `T?` maps onto its value.
  - **Exception: a struct that is a collection,** such as `ImmutableArray<T>`, is left out. As a `T?`, it still takes a source of its own type unchanged, because the engine can't build a struct collection.
- **Other effects,** all because `T?` now maps as `T`:
  - **Scalar maps:** a map registered for a scalar `T`, such as a `ConvertUsing` from text to an enum, now applies to `T?` too. Before, `T?` got the built-in conversion.
  - **Wrapper sources:** take a source with a member named `Value` that used to fill `Nullable<T>`'s constructor by convention, such as a wrapper type. It now maps by `T`'s members, as `Map<T>` always did for it.
  - **Error message:** a `T?` that can't be mapped throws with a message that names `T`, not `Nullable<T>`.
  - **Cycles:** a reference cycle through a `T?` member now throws `MappingRecursionException`, as one through a `T` member does. Before, it gave defaults.
- **Where it lands:** #12. Tests that fail without the change cover four things: the fix, the collection exception, and the scalar-map and wrapper effects.

*2026-12-03: for a `T?` map that configures nothing, [FU-01](../../0.2.0/specs/2026-12-03-nullable-map-and-exceptions-design.md) replaces the rule that a map registered for the `T?` pair comes first. From 0.2.0, such a map is passed over.*

## Left to the builder

- The internal annotations (MP-05) and the order of the files within work item 3.
- The test names, the fixture types, and how the scalar-conversion cases are grouped.
- The exact nesting depth used in the depth-limit test, found from the engine.
- Which test the README's usage sample is copied from.
