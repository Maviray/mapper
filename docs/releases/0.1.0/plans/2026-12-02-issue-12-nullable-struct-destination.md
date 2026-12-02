# Issue 12: Map a nullable struct destination through the map for its struct. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a non-null source maps to `T?`, where `T` is a struct, exactly as it maps to `T`, instead of to a `T` with every member at its default.

**Architecture:**
- **The fix:** `ObjectMapper.MapCore` first looks up a map registered for the `T?` pair itself, as it does today. When there is none and the destination is `Nullable<T>`, it maps to `T` instead. Everything after that point (a registered map, a collection mapping, a convention map, a scalar conversion) then sees `T`.
- **Why the result needs no conversion:** the runtime boxes a `T?` that has a value as a `T`, so the boxed result serves both.

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Mapper port design](../specs/2026-12-02-mapper-port-design.md), decision MP-15. Also MP-07, Goal 1 and MP-08.

**Before you start:** PR #11 (issue #7) is merged. Cut `feature/12-nullable-struct-destination` from `develop` (4bfdee9). The suite has 78 tests. The spec amendment (MP-15) and this plan are in the working tree, and they are committed in Task 2.

## Global Constraints

- **Behaviour changes only as MP-15 states.** Before the fix, a non-null source mapped to `T?` gives a `T` whose members are at their defaults. From 0.1.0:
  - a non-null source maps to `T?` exactly as it maps to `T`;
  - a map registered for the `T?` pair itself still comes first;
  - a null source still gives `null` or the destination passed in;
  - mapping onto an existing `T?` maps onto its value.
- **No relaxation, no new warnings.** The library stays nullable-annotated (MP-04, MP-05).
- **Tests:** they follow the #6 conventions:
  - namespace `Maviray.Mapper.Tests`, one public class per file;
  - private nested fixtures, AwesomeAssertions, sentence names;
  - every profile constructs without throwing.
- **Commits** are signed, staged by path, with subjects starting `#12`. Nothing private is named (MP-08).

## Review Focus

1. **A scalar into a nullable scalar,** such as `int` into `int?`, or text into an enum `?`.
   - **Expected:** the same value as before, unless a map is registered for the scalar `T`. That map now applies to `T?` too (MP-15, amended after the review).
   - **Pinned:**
     - the existing `ScalarConversionTests` pin `int` into `int?`;
     - `A_converter_registered_for_an_enum_also_maps_its_nullable`, added after the review, pins the registered-map case.
2. **A map registered for the `T?` pair itself.** Expected: it still wins over the map for `T`. Pinned by Task 1, `A_map_registered_for_the_nullable_struct_itself_comes_first`.
3. **A null source, or a null source member.** Expected: `null`, as before. Pinned by Task 1:
   - `Map_of_a_null_source_to_a_nullable_struct_is_null`;
   - `A_null_nullable_struct_member_stays_null`.
4. **Mapping onto an existing `T?`.** Expected: its value is mapped and returned. Pinned by Task 1, `Map_onto_an_existing_nullable_struct_maps_its_value`.

---

### Task 1: Tests, then the fix

**Files:**
- Create `tests/Maviray.Mapper.Tests/NullableStructDestinationTests.cs`.
- Modify `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`MapCore`).

**Interfaces:** none change. `MapCore`'s signature stays as #7 left it.

- [ ] **Step 1: Write the tests.**

  **Fixtures:**
  - `Point { int X }`, a class, and `PointDto { int X; string? Label }`, a **struct**.
  - `Shape { Point? P }` and `ShapeDto { PointDto? P }`.
  - `PointProfile` maps `Point → PointDto` with `ForMember(d => d.Label, o => o.MapFrom(s => "p" + s.X))`, and `Shape → ShapeDto` by convention.
  - `NullablePairProfile` maps `Point → PointDto?` with `ConvertUsing(_ => new PointDto { X = -1 })`.

  **Tests:**

  ```csharp
  // Fail before the fix: each gives a PointDto with X = 0 and Label = null, or the existing value unchanged.
  Mapper(new PointProfile()).Map<PointDto?>(new Point { X = 7 })
      .Should().Be(new PointDto { X = 7, Label = "p7" });                    // Map_to_a_nullable_struct_uses_the_map_for_the_struct

  Mapper(new PointProfile()).Map<ShapeDto>(new Shape { P = new Point { X = 7 } }).P
      .Should().Be(new PointDto { X = 7, Label = "p7" });                    // A_nullable_struct_member_is_mapped_through_the_map_for_the_struct

  PointDto? existing = new PointDto { X = 1, Label = "old" };
  Mapper(new PointProfile()).Map(new Point { X = 7 }, existing)
      .Should().Be(new PointDto { X = 7, Label = "p7" });                    // Map_onto_an_existing_nullable_struct_maps_its_value

  // Pins: pass before and after the fix.
  Mapper(new NullablePairProfile()).Map<PointDto?>(new Point { X = 7 })
      .Should().Be(new PointDto { X = -1 });                                 // A_map_registered_for_the_nullable_struct_itself_comes_first

  Mapper(new PointProfile()).Map<PointDto?>(null).Should().BeNull();       // Map_of_a_null_source_to_a_nullable_struct_is_null

  Mapper(new PointProfile()).Map<ShapeDto>(new Shape { P = null }).P
      .Should().BeNull();                                                    // A_null_nullable_struct_member_stays_null
  ```
- [ ] **Step 2: Run them.** `dotnet test -c Release`. Expected: FAIL, the first three tests only. The pins and the other 78 tests pass.
- [ ] **Step 3: Fix.** In `MapCore`, put this right after the registered-map lookup and before the collection check:

  ```csharp
  // MP-15: with no map for the T? pair itself, a T? destination maps as T.
  if (Nullable.GetUnderlyingType(destinationType) is { } underlyingType)
  {
      return MapCore(source, declaredSourceType, underlyingType, destination, context);
  }
  ```
- [ ] **Step 4: Run all tests.** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. Expected: `0 Warning(s)`, and PASS, 84.
- [ ] **Step 5: Commit.** `#12 map a nullable struct destination through the map for its struct`

### Task 2: Records and the pull request

**Files:**
- Create `docs/releases/0.1.0/execution-logs/2026-12-02-issue-12-nullable-struct-destination.md`.
- Modify `docs/releases/0.1.0/README.md`.
- Add this plan, and the spec amendment (MP-15) already in the working tree.

- [ ] **Step 1: Write the execution log:** the commits, the test counts, every ruling, and later the review.
- [ ] **Step 2: Update the release index.**
  - **#7 row:** "Done, 2026-12-02, merged in [#11](https://github.com/Maviray/mapper/pull/11)".
  - **New row for #12:** "Map a nullable struct destination through the map for its struct (MP-15)", In review, with plan and log links.
  - **Spec row's scope:** "three work items" becomes "four work items".
- [ ] **Step 3: Commit.** `#12 record the plan, the log and the MP-15 amendment`
- [ ] **Step 4: Final review, then push and open the PR into `develop`.**
  - The PR body states the behaviour change: MP-15, including the wrapper-type effect that MP-15 names.
  - *Build and test* must pass.
