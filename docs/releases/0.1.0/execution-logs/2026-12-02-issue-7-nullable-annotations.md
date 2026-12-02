# Issue 7: Annotate for nullable reference types. Execution log

**Date:** 2026-12-02. **Plan:** [issue 7](../plans/2026-12-02-issue-7-nullable-annotations.md). **Branch:** `feature/7-nullable-annotations`, cut from `develop` at e24f35a.

The maintainer ruled on 2026-12-02 that the message of `MappingRecursionException` is corrected in #7. The spec records the ruling as MP-14, and the plan gained Task 4 for it. No pin failed, so no other behaviour needed a ruling.

## Task 1: Pins for the null inputs (9d7b945)

- **Pins:** 8 tests in `NullContractTests`, all passing on their first run. The suite has 71 tests.
- **The first build failed, for a reason outside the code:**
  - When the plan was written, the library had been built once with nullable enabled, to count the warnings.
  - Incremental build kept that DLL, so the tests compiled against non-nullable annotations.
  - A build with `--no-incremental` fixed it, with no change to the code.

## Task 2: The annotations (3bbf02c)

- **Failing test:** `PublicApiNullabilityTests` (5 tests) failed while the library was oblivious. Every state read `Unknown`, and no `NotNullIfNotNull` attribute was present.
- **The annotation:** `<Nullable>disable</Nullable>` is removed. The public API is annotated as MP-04 states it, and the engine's types as they behave (MP-05).
  - The edits were applied as anchored replacements, each with an asserted count.
  - The library then built with 0 warnings.
- **One edit undone:** a first draft replaced `Where(type => type != null)` in `GetLoadableTypes` with `OfType<Type>()`. It was put back, with a `!`, so that no runtime path changes.
- **The `!` operator:** it is used only after a check the compiler can't follow:
  - a `Where` filter;
  - `IsArray` before `GetElementType()`;
  - lookups of `ICollection<T>` members;
  - `Activator.CreateInstance` of a profile type checked for a public parameterless constructor.
- **Tests:** the build reported exactly the four warnings the plan predicted, at the `(string)ctx.Items["scope"]` casts in `ContextFlowTests` and `ContextTests`. Each became `(string?)`.
- **Result:** no `#nullable disable`, `#pragma`, `NoWarn` or `SuppressMessage` in `src/`. The suite passes (76).

## Task 3: Doc comments (4eeab1c)

Each statement is backed by a test:

| Comment | Backed by |
| --- | --- |
| `IObjectMapper` no longer mentions DI: a mapper comes from `CreateMapper()` | Every test that builds a mapper |
| What each `Map` overload returns for a null source | `NullSourceTests` and the `Map` annotations. The options overloads and the non-generic one go through the same `MapCore` path. |
| How a collection destination is filled | `ExistingDestinationTests` |
| The null-safety scopes of `MapFrom` | `NullSafeSelectorTests` |
| `ForMember` and `ForPath` | `MemberSelectionTests` |
| What `FromAssemblies` skips | `ProfileDiscoveryTests` and `NullContractTests` |
| `Items` values may be null | `NullContractTests` |

The build has 0 warnings, so every `cref` resolves. The suite passes (76).

## Task 4: The exception message (b79aae2)

- **Failing test:** `The_exception_message_names_the_pair_and_the_likely_cause` failed with the old ending, "…this mapper cannot map cyclic graphs."
- **Fix:** the message ends "…which this mapper can't map." The suite passes (77).

## Task 5: Records

- The spec gained MP-14.
- The release index now shows #6 as done and #7 as in review.

## Review

A fresh reviewer read the whole branch, e24f35a..aaf60a9, and found no critical issue.

**What it checked:**
- It decoded the IL of the library before and after the branch. All 259 methods are identical, except the string literal that MP-14 corrects, so no runtime path changed.
- It rebuilt each commit on its own. Each one builds with 0 warnings and passes its suite.
- It ran the new tests against the oblivious library. The five `PublicApiNullabilityTests` fail there, so they aren't vacuous, and the eight pins pass.
- A probe with nullable enabled dereferenced the result of all seven `Map` overloads, with a non-null source, without `!` and without a warning.

**Fixed on this branch:**

1. **A converter or factory that returns null breaks the annotation.** Take a profile that declares a nullable destination, such as `CreateMap<string, Uri?>()`, with a `ConvertUsing` converter that returns null for a non-null source. `Map` returns null, although its annotation promises non-null.
   - **Kept:** MP-04 stands. Dropping the attribute would cost every caller Goal 3, and throwing on a null result would change behaviour.
   - **Changed:** the docs of `ConvertUsing` and `ConstructUsing` now say the delegate must return a non-null object (87416fd).
2. **The doc comments said a `ConvertUsing` pair maps onto the destination.** Task 3 wrote that the two `Map` overloads that take a destination return it "mapped". A `ConvertUsing` pair returns the converter's result and leaves the destination as it was. The comments now say so. `ConvertUsing_onto_an_existing_object_returns_the_converted_object_and_leaves_the_destination_as_it_was` pins the behaviour (f47a7d5). It passed on its first run, because the behaviour existed and only the comment was wrong. The suite has 78 tests.

**Reported to the maintainer (MP-07), not fixed here:** a non-null source mapped to a `Nullable<T>` struct destination comes back with default members. That happens both at the top level and for a member. For example, `Map<PointDto?>(point)` gives a `PointDto` whose members are all default. The engine did this before #7, and Goal 1 rules out a fix in this item.

**Left for later, as minor:**
- **Untested doc sentences:** what four `Map` overloads return for a null source has no test of its own:
  - the two options overloads;
  - the destination-plus-options overload;
  - the non-generic overload.

  The reviewer's probe shows the sentences are true.
- **Gaps in `PublicApiNullabilityTests`' sweep:**
  - it skips protected members;
  - it reads only the top-level state of each type;
  - it doesn't check that it collected anything.
- **One `!` missing from Task 2's list:** the second `!` in `CollectionMapper.cs:77` applies to the boxed `bool` that `IsReadOnly` returns, which isn't one of the three cases Task 2 lists.
