# Issue 12: Map a nullable struct destination through the map for its struct. Execution log

**Date:** 2026-12-02. **Plan:** [issue 12](../plans/2026-12-02-issue-12-nullable-struct-destination.md). **Branch:** `feature/12-nullable-struct-destination`, cut from `develop` at 4bfdee9.

The review of #7 found this defect. On 2026-12-02 the maintainer ruled under MP-07 that it is fixed before 0.1.0 ships. The spec records the ruling as MP-15.

## Task 1: Tests, then the fix (2d79327)

- **Failing tests.** Three tests failed for the stated reason, each with a `PointDto` whose `X` was 0 and whose `Label` was null:
  - `Map_to_a_nullable_struct_uses_the_map_for_the_struct`;
  - `A_nullable_struct_member_is_mapped_through_the_map_for_the_struct`;
  - `Map_onto_an_existing_nullable_struct_maps_its_value`.
- **Pins.** Three tests passed before the fix, and pass after it:
  - `A_map_registered_for_the_nullable_struct_itself_comes_first`;
  - `Map_of_a_null_source_to_a_nullable_struct_is_null`;
  - `A_null_nullable_struct_member_stays_null`.
- **Fix:** when `MapCore` finds no map for the `T?` pair itself, it maps a `T?` destination as `T`. Because the runtime boxes a `T?` that has a value as a `T`, the result needs no conversion back.
- **Result:** the library builds with 0 warnings, and the suite passes (84). `ScalarConversionTests`, which pins nullable scalar conversions, still passes.

## Task 2: Records

- The spec gained MP-15.
- The release index shows #7 as done and #12 as in review, and the spec's row counts four work items.

## Review

A fresh reviewer read the branch, 4bfdee9..74347ca, and found no critical issue.

**What it checked:**
- It ran about 80 scenarios through the public API on the base and the head, and compared the results.
- **Routes into `T?` that now map as `T`:**
  - a `ForPath` leaf;
  - a constructor parameter;
  - lists, arrays and dictionaries of `T?`;
  - `ConvertUsing` and `ConstructUsing` registered for `T`;
  - `Items`.
- **What stays the same:** depth accounting and the `MapFrom` annotations from MP-04. Nullable scalar values don't change unless a map is registered for the scalar.
- **Struct types that work now, beyond the fixtures:**
  - `DateOnly?` and `TimeOnly?`, which used to come back as their defaults;
  - strongly-typed ID structs, which used to throw.

**Fixed on this branch:**

1. **A nullable struct collection that used to map now threw.** For example, an `ImmutableArray<string>` member mapped to an `ImmutableArray<string>?` member threw `ArgumentException`. The redirect had sent it to the collection mapper, which can't build a struct collection.
   - **Fix:** struct collections are left out of the redirect, so they keep the previous behaviour (e8cff9d).
   - **Test:** `A_nullable_struct_collection_member_takes_the_source_value_as_before` failed, then passed with the fix.
2. **Two effects of mapping `T?` as `T` had no test:**
   - a map registered for a scalar now applies to its `?`;
   - a wrapper with a `Value` member maps as `T` does.

   They are now pinned by `A_converter_registered_for_an_enum_also_maps_its_nullable` and `A_wrapper_maps_to_a_nullable_struct_as_it_maps_to_the_struct` (4868758). Both fail when the redirect is disabled.
   - **Records:** MP-15 now lists every effect, including the exception message that names `T` and cycles through a `T?` member. The plan's Review Focus #1 is corrected. The suite has 87 tests.

**Correction to Task 1:** this log said all three failing tests got `X` = 0 and a null `Label`. That is true of two of them. `Map_onto_an_existing_nullable_struct_maps_its_value` got the existing value back unchanged (`X` = 1, `Label` "old").

**Reported to the maintainer, not changed:** a plain `CreateMap<S, T?>()`, with no `ConvertUsing` or `ConstructUsing`, still wins over the map for `T`, and still gives defaults. That follows MP-15's rule that the `T?` pair comes first.

**Left for later, as minor:**
- No test pins a nullable scalar destination other than `int?`, such as an enum `?`, `Guid?` or `DateTime?`. The reviewer's probes show them unchanged.
- MP-03 still says "three work items".
