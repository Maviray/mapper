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
