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
