# Issue 17: Nullable maps and exceptions. Execution log

**Date:** 2026-12-03. **Plan:** [issue 17](../plans/2026-12-03-issue-17-nullable-map-and-exceptions.md). **Branch:** `feature/17-nullable-map-and-exceptions`, cut from `develop` at f2be83a. **Spec:** [nullable maps and exceptions](../specs/2026-12-03-nullable-map-and-exceptions-design.md), approved 2026-12-03 and committed with FU-05 in 5f5bae1.

The suite had 88 tests before the work, and the library built with 0 warnings.

## Task 1: An empty map for a nullable struct maps as the struct, FU-01 (651b505)

- **Failing tests.** Three tests failed for the stated reason. Each got `PointDto { X = 0, Label = null }`:
  - `An_empty_map_for_a_nullable_struct_maps_as_the_struct`;
  - `An_empty_map_for_a_nullable_struct_member_maps_as_the_struct`;
  - `An_empty_map_for_a_nullable_struct_declared_for_an_interface_maps_as_the_struct`.
- **Pin.** `A_nullable_struct_map_configured_only_with_ForCtorParam_still_comes_first` passed before the fix, and passes after it.
- **Fix:**
  - `TypeMapConfiguration.ConfiguresNothing`.
  - A filter in the `MappingConfiguration` constructor. It leaves out a map to `T?`, where `T` is a struct that isn't a collection, when that map configures nothing.
  - `MappingProfile.CreateMap` gained `<remarks>` that state the rule.
- **Result:** 0 warnings, and the suite passes (92).

## Task 2: Exceptions from the user's code reach the caller as thrown, FU-02 (ab4ac30)

- **Failing tests.** All 16 new tests in `UserCodeExceptionTests` failed with `TargetInvocationException`. There is one test for each place the engine calls user code through reflection, and one for an exception two levels down the graph.
- **Fix:**
  - `UnwrappedReflection` makes every reflection call with `BindingFlags.DoNotWrapExceptions`.
  - Each call site in `ObjectMapper`, `CollectionMapper`, `TypeMapFactory` and `MappingConfiguration.FromAssemblies` uses it.
  - `IObjectMapper` and `FromAssemblies` state the behaviour in their docs.
- **The check for remaining calls:** it finds one direct reflection call left, `configureOptions?.Invoke(options)`. That is a delegate call.
- **Result:** 0 warnings, and the suite passes (108).

## Task 3: How a failed fill leaves an existing collection, FU-03 (0ed4088)

- **Pin.** `Map_onto_an_existing_list_leaves_it_unchanged_when_an_element_fails_to_map` passed on its first run, as the plan expected. Elements were already mapped before the clear, and Task 2 made the exception arrive unwrapped.
- **Shown to fail:** with the destination cleared before the elements are mapped, that test alone failed. The source was then restored.
- **Docs:** the `<remarks>` of both `Map` overloads that take a destination state both failure cases.
- **Result:** 0 warnings, and the suite passes (109).

## Task 4: Tests for behaviour that had none, FU-04 (4835594)

- **New tests:**
  - three null-source tests, covering the two options overloads, the destination-plus-options overload and the non-generic `Map`;
  - nullable enum, `Guid` and `DateTime` destinations.
- **The sweep:** `Every_reference_in_the_public_API_is_not_null_except_the_nullable_ones` replaces `Every_other_reference_in_the_public_API_is_not_null`.
  - It reads protected members and nested nullability.
  - It names the 12 nullable positions exactly.
  - It requires at least 74 positions.
- **All pass,** as expected, since they pin behaviour that exists. The suite has 115 tests.
- **Shown to fail.** Each break was applied, the suite run, and the file restored:

  | Break | Result |
  | --- | --- |
  | `MapCore` throws at its null-source check | 17 fail, including the 3 null-source tests and the 3 nullable value tests |
  | The MP-15 redirect returns `null` | 12 fail, including the 3 nullable value tests |
  | `ResolutionContext.Items<1>` removed from the sweep's list | the sweep fails, naming it |
  | `BindingFlags.NonPublic` dropped from the sweep | the sweep fails: at least 74 expected, 73 found |

## Rulings

- **Task 2, the check for remaining calls:** the plan's grep also matched the helper's own call sites, such as `UnwrappedReflection.GetValue(`. It was rerun with those lines filtered out, which checks what the plan intended. Cost if wrong: none, because each remaining line was read.
