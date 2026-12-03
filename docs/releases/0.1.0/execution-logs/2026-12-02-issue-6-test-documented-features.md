# Issue 6: Test every documented feature. Execution log

**Date:** 2026-12-02. **Plan:** [issue 6](../plans/2026-12-02-issue-6-test-documented-features.md). **Branch:** `feature/6-test-documented-features`, cut from `develop` at 923298b.

The maintainer ruled under MP-07 that the five defects found in the review of #5 are fixed in 0.1.0. The spec records the ruling as MP-13. Every pin passed on its first run, so no other behaviour needed a ruling. Each fix started with a test that failed for the stated reason.

## Task 1: Profile discovery, and fix 5 (004d27a, 0f71016)

- **Pins:** 3 tests, all passing, 22 in the suite.
- **Fix 5:** `FromAssemblies_skips_open_generic_profiles` failed together with the two `FromAssemblies` pins, all with `ArgumentException` ("…ContainsGenericParameters is true"). `IsProfileType` now skips open generic types, and the suite passes (23).

## Task 2: Null-safe selectors, and fixes 1 and 2 (abd4d54, 8606afd)

- **Pin:** `MapFrom_yields_null_when_a_link_in_the_chain_is_null` passed before both fixes and after them.
- **Fix 1:** the two nested-lambda tests failed with "variable 'l' … referenced from scope '', but it is not defined". So did the three `FromAssemblies` pins, because `MapFrom` compiles when the profile is constructed. The rewriter now gives a nested lambda its own guards.
  - The plan's `Guard` helper took an `IReadOnlyList`. Analyzer CA1859, enforced as an error, requires the concrete `List` on a private method, so the helper takes a `List`.
- **Fix 2:** the conditional and `??` tests gave `null`, and the `&&` test gave `false`. Conditional branches, both operands of `??`, and the right operand of `&&` and `||` now guard their own chains. The class's remarks describe the scopes. The suite passes (29).

## Task 3: Configuration options, and fix 4 (9979588, bae9e24)

- **Pins:** 7 tests, all passing (36).
- **Fix 4:** `ForMember_rejects_a_nested_destination_member` failed because nothing was thrown. `GetMemberName` now accepts only a member of the lambda's own parameter, and otherwise throws `ArgumentException` naming `ForPath`. `ForMember_accepts_a_value_type_member`, which goes through the boxing conversion, still passes (37).

## Task 4: Context flow (de03117)

- **Pins:** 4 tests, all passing (41).

## Task 5: Destinations and sources, and fix 3 (9c58da1, eb0fb24)

- **Pins:** 10 tests, all passing (51).
- **Fix 3:** `Map_onto_an_existing_list_fills_it` failed because a different instance was returned. `CollectionMapper.Map` now takes the destination, and clears and fills it when it is a changeable `ICollection<T>` of the element type. The array and read-only pins still pass (52).

## Task 6: Scalar conversions and the nesting limit (6eb852b)

- **Pins:** 7 tests, all passing (59).
- **Nesting limit:** the boundary is as the plan read it from the engine. A chain of 10 objects maps, and a chain of 11 throws `MappingRecursionException` with `MaxDepth` 10.

## Coverage of the README's *What it covers*

| Feature | Tests |
| --- | --- |
| Profiles: `MappingProfile`, `CreateMap`, scanning or passing profiles | `ProfileDiscoveryTests` (4); every test from #5 declares its maps in a profile |
| Member configuration: `MapFrom`, `Ignore`, `Condition`, null-safe `MapFrom` | `MemberMappingTests` (from #5, 4), `NullSafeSelectorTests` (9), `MemberSelectionTests` (3) |
| Records and immutable types: constructor parameters by name, `ForCtorParam`, `ConstructUsing` | `CtorAndRecordMappingTests` (from #5, 3), `CtorParamValidationTests` (1), `ContextFlowTests.ForCtorParam_MapFrom_with_context_reads_Items` |
| Nested destinations: `ForPath`, intermediates created on demand | `PathMappingTests` (from #5, 2), `PathOptionTests` (2), `ContextFlowTests.ForPath_MapFrom_with_context_reads_Items` |
| Reverse and custom maps: `ReverseMap`, `ConvertUsing` | `CollectionAndGraphTests.ReverseMap_maps_both_directions` (from #5), `ConvertUsingTests` (3) |
| Convention maps | `ConventionMapTests` (from #5), `ProfileDiscoveryTests.FromAssemblies_skips_profiles_it_cannot_create` |
| Collections and object graphs: lists, arrays, nested objects | `CollectionAndGraphTests` (from #5, 3), `ArrayMappingTests` (2), `NestingLimitTests` (2) |
| Per-call context: `Items` anywhere in the graph | `ContextTests` (from #5), `ContextFlowTests` (4) |
| Mapping onto an existing instance, and the non-generic `Map` | `ExistingDestinationTests` (5), `NonGenericMapTests` (1) |
| *Not in scope:* cyclic graphs throw `MappingRecursionException` | `RecursionGuardTests` (from #5), `NestingLimitTests` |
| Behaviour the README doesn't list yet: scalar conversions, null sources, maps for base types | `ScalarConversionTests` (5), `NullSourceTests` (1), `BaseTypeMapTests` (2) |

## Task 7: Records and the pull request

- The spec gained MP-13, and MP-09 gained the line on member access. The release index row for #6 is updated.

## Review

A fresh reviewer read the whole branch, 923298b..1bf3c95. It ran a probe app against the engine before and after the branch, and reran the suite with each fix reverted: every fix test fails without its fix. It found no critical issue, and three important ones, all fixed on this branch:

1. **Fix 4 rejected a pattern that worked before.** In a generic helper constrained to an interface but not to `class`, the compiler writes `d => d.Id` as `d => ((IHasId)d).Id`, and `ForMember` threw. Casts of the parameter are now unwrapped (524d525). `ForMember_accepts_a_member_reached_through_a_cast_of_the_destination` failed first, together with the `FromAssemblies` pins, because its profile threw while being constructed.
2. **Three MP-13 scopes had no test:** the true branch of a conditional, the right operand of `??`, and the right operand of `||`. Each now has a pin.
3. **`ForPath_Ignore_leaves_the_path_unset` couldn't fail,** because a path with no `MapFrom` is skipped anyway. It now configures `MapFrom` as well.

For items 2 and 3, the four tests were shown to fail by breaking each behaviour in turn (scoping removed from that operand, `Ignore` turned into a no-op), and passed once the source was restored. The suite has 63 tests.

Left for later, as minor:

- A chain on the outer lambda's parameter inside a nested lambda, such as `s => s.Lines.Select(l => s.Address.City)`, now gives `null` for each element instead of `null` for the whole selector. MP-13 (item 1) states this: every chain inside a nested lambda is guarded there.
- The public XML docs don't yet describe the MP-13 behaviour: the null-safety wording of `MapFrom`, `Map` onto an array or a read-only collection, `ForMember` pointing to `ForPath`, and `FromAssemblies` skipping open generic types. #7 rewrites every public doc comment as it annotates them.
- When the destination passed to `Map` is filled and one of its `Add` calls throws (for example a `SortedSet` of items that can't be compared), the destination is left cleared and partly filled, and the exception arrives wrapped in `TargetInvocationException`.
