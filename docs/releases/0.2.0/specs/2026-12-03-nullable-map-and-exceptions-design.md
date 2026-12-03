# Nullable maps and exceptions: design

**Status:** approved, 2026-12-03. Release 0.2.0. Work item: [#17](https://github.com/Maviray/mapper/issues/17).

## Intent

0.1.0 shipped with two defects found after its reviews, and with test gaps that the reviews left for later. Release 0.2.0 fixes the defects, adds the missing tests and corrects the 0.1.0 records. Each choice below is made on what serves the library's users best. Before 1.0, a minor release may change behaviour, and anyone who depends on the 0.1.0 behaviour adjusts when they upgrade.

## Goals, non-goals, anti-goals

**Goals:**
1. An empty `CreateMap<S, T?>()` stops giving default members without a word (FU-01).
2. An exception thrown by the user's own code reaches the caller as it was thrown (FU-02).
3. Every documented behaviour that has no test gets one (FU-03, FU-04).

**Non-goals:**
- The roadmap items: a dependency-injection package, a configurable nesting limit, nuget.org, benchmarks.
- Rolling back a collection whose `Add` throws (FU-03).

**Anti-goals:**
- A change to any behaviour this design doesn't name.
- A new public type.
- A test that can't fail.

## Constraints

- The 0.1.0 build rules hold: analyzers at `10.0-recommended`, warnings as errors, nullable enabled, XML docs, and no package dependency.
- Each behaviour change lands after a test that fails without it.
- Nothing private reaches this repository (MP-08).

## Approaches

The maintainer chose both on 2026-12-03.

| Defect | Option | Trade-off | |
| --- | --- | --- | --- |
| Empty `T?` map | **Map it as `T`** | The declaration's intent, "map S to T?", is clear, and now it works | **Chosen** (FU-01) |
| | Reject it in `AssertConfigurationIsValid` | Fails fast, but refuses a declaration whose intent is clear. A `ReverseMap` from a `T?` source would also create a map that fails validation. | |
| | Leave it, and document it | The wrong values stay | |
| Wrapped exceptions | **Let the exception through** | Callers catch what their code threw. No new type. | **Chosen** (FU-02) |
| | Wrap it in a new `MappingException` | Names the failing pair, but adds a public type, and callers must unwrap to catch a validation error | |
| | Leave it, and document it | Callers keep unwrapping `TargetInvocationException` | |

## Decisions

**FU-01 · An empty map for a nullable struct maps as the struct.** This replaces one rule of MP-15, "a map registered for the `T?` pair itself still comes first", for a map that configures nothing.

- **In 0.1.0:** take a profile that declares `CreateMap<PointSource, PointDto?>()` and configures nothing on it. `Map<PointDto?>(new PointSource { X = 3, Y = 4 })` gives `PointDto(0, 0)`, and so does a `PointDto?` member. `AssertConfigurationIsValid` passes.
  - **Why:** the empty map builds `T?` through `Nullable<T>`'s constructor. Its `value` parameter takes a source member named `Value` by convention, and any other source leaves it at `default(T)`.
- **From 0.2.0:** that map is passed over. A map is passed over when:
  - it is registered for a pair whose destination is `T?`, where `T` is a struct that isn't a collection;
  - it configures nothing: no `ConvertUsing`, `ConstructUsing`, `ForMember`, `ForCtorParam` or `ForPath`.

  The pair then maps as MP-15 maps a `T?` with no map: through `T`'s registered map, a convention map or a scalar conversion. The example gives `PointDto(3, 4)`.
- **A `T?` map that configures anything** still comes first, as MP-15 says.
- **Wrapper sources,** added 2026-12-03 after the review of #17.
  - **The change:** a source with a member named `Value`, such as `CustomerId { Guid Value }`, is no longer unwrapped by an empty `T?` map. It maps as `T` does, as MP-15 already made it map to a `T?` with no map.
  - **Why it stands:** `Map<T>` never unwrapped such a source. The unwrapping came from the name of `Nullable<T>`'s constructor parameter, not from a rule of the mapper.
  - **To unwrap:** configure the map, with `ForCtorParam("value", p => p.MapFrom(s => s.Value))` or a `ConvertUsing`.
- **Other effects,** all because the map is passed over:
  - an empty `T?` map in a later profile no longer replaces a configured one from an earlier profile;
  - mapping onto an existing `T?` maps onto its value, instead of returning it unchanged;
  - a pair that `T` can't map throws when it is mapped, instead of giving defaults. `AssertConfigurationIsValid` doesn't catch it, as for any pair with no map.
- **Unchanged:** `AssertConfigurationIsValid`.
- **Tests that fail without the change:** a top-level `Map<T?>` and a `T?` member.
- **Pins, which pass already:**
  - a `T?` map with `ConvertUsing` or `ForCtorParam` still comes first;
  - a wrapper source maps to `T?` as it maps to `T`;
  - a `T?` map with `ForCtorParam("value", …)` unwraps a wrapper source.

**FU-02 · An exception from the user's code reaches the caller as thrown.**

- **In 0.1.0:** the engine calls some of the user's code through reflection. An exception thrown there arrives as `TargetInvocationException`, with the real exception as its `InnerException`. That code is:
  - destination constructors, including record constructors and parameterless ones;
  - property getters and setters;
  - a collection's `Clear` and `Add`;
  - the intermediate objects that `ForPath` creates;
  - the profile constructors that `FromAssemblies` calls.
- **From 0.2.0:**
  - The caller gets the same exception object, with the stack trace from where it was thrown.
  - The engine never throws `TargetInvocationException`.
- **Unchanged:**
  - the exceptions the engine throws itself: `MappingRecursionException`, the `InvalidOperationException` for a pair it can't map, and the `ArgumentException`s from configuration;
  - the delegates `MapFrom`, `ConvertUsing`, `ConstructUsing` and `Condition`, which already throw unwrapped.
- **Tests that fail without the change:** one for each kind of call in the list above.

**FU-03 · A failure while filling an existing collection is documented.**

- **Element failures:** elements are mapped before the destination is cleared. So when an element fails to map, the destination is left unchanged. A test pins this.
- **`Add` failures:** when the destination's own `Add` throws, the destination is left cleared and partly filled. A `SortedSet` of elements that can't be compared is an example. An arbitrary `ICollection<T>` can't be rolled back, so this stays. FU-02 lets the exception through as thrown.
- **The docs:** the `<remarks>` of the two `Map` overloads that take a destination state both points.

**FU-04 · Tests for behaviour that has none.** No behaviour changes. Each test passes against the shipped engine, and the builder shows that each one fails when the behaviour it pins is broken.

- **Null sources:** what these four overloads return for a null source, as their docs state:
  - `Map<TDestination>(source, options)`;
  - `Map<TSource, TDestination>(source, options)`;
  - `Map<TSource, TDestination>(source, destination, options)`;
  - `Map(source, sourceType, destinationType)`.
- **The sweep in `PublicApiNullabilityTests`:**
  - it also reads protected members;
  - it reads the nullability of generic type arguments and array elements, not only the top-level state;
  - it fails if it collects fewer members than the public API has today.
- **Nullable value destinations other than `int?`:** an enum `?`, `Guid?` and `DateTime?` map as their non-nullable types do, and a null source gives `null`.

**FU-05 · The 0.1.0 records.**

- **The 0.1.0 spec:** each of two decisions gets one dated line.
  - MP-03 notes that MP-15 added a fourth work item, #12.
  - MP-15 points to FU-01.
- **The 0.1.0 plans and execution logs** stay as written.

**FU-06 · Tracking and release.**

- **Tracking:** one GitHub issue in a new `v0.2.0` milestone, with one plan, one execution log and one pull request into `develop`. This design and the 0.2.0 release index ride on that branch.
- **Release:** 0.2.0 follows the 0.1.0 flow.
  - `release/v0.2.0` is cut from `develop`.
  - The README refresh states FU-01 under nullable structs and FU-02 under failures.
  - The release pull request into `main` is merged with a merge commit.
  - Then come the back-merge and `next-version` 0.3.0.

## Left to the builder

- Where the FU-01 check lives: when the configuration is compiled, or when a map is resolved.
- How reflection calls stop wrapping:
  - either `BindingFlags.DoNotWrapExceptions`, or rethrowing the inner exception through `ExceptionDispatchInfo`;
  - either way, the exception object and its stack trace must be the original's.
- Test names and fixtures.
- How to test a profile constructor that throws without breaking the other tests that scan the test assembly.
