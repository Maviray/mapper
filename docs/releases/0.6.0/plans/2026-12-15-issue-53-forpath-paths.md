# Issue 53: Reject a ForPath whose path doesn't start at the destination. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `ForPath` accepts only a chain of instance properties that starts at the destination, and rejects anything else when it is declared, with a message that names the expression and the fix.

**Architecture:**
- **The shape check:** `ReflectionHelper.TryGetMemberPath` walks the lambda's body and returns the property chain only when it ends at the lambda's parameter. It replaces `GetMemberPath`, whose only caller is `ForPath`.
- **The message:** `MappingExpression.ForPath` throws CP-06's `ArgumentException` when the check fails, before SD-02 and SD-01.
- **Docs:** `ForPath`'s XML docs and the Claude Code skill (CP-12).

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Constructor members and paths](../specs/2026-12-15-constructor-members-and-paths-design.md), decision CP-06 and #53's part of CP-12.

**Before you start:**
- **Branch:** `feature/53-forpath-paths`, cut from `develop` after #52's pull request has merged. #52 and this issue both edit `MappingExpression.cs`, `IMappingExpression.cs` and the skill's error table.
- **Suite:** as `develop` has it after #52, `0 Warning(s)`.
- **This plan:** committed on #52's branch, with the index's #53 row linking it, as `#53 plan the check of a ForPath's path`. It reaches `develop` with #52.

## Global Constraints

- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. The core package references nothing.
- **No public API is added or removed.** Only behaviour, messages and docs change.
- **The message is the spec's, word for word.** For `d => ((Box)d.Shipping).City`: `ForPath 'd => Convert(d.Shipping, Box).City' must be a chain of properties starting at the destination, such as d => d.Shipping.City.`
  - The expression is the lambda's `ToString()`. The example, `d => d.Shipping.City`, is fixed text.
  - The parameter name is `destinationPath`, so `Message` ends with ` (Parameter 'destinationPath')`.
  - The message "must be a property-access chain", with the parameter name `expression`, goes.
- **What is accepted:** after one cast around the whole body, a chain of one or more instance properties. Under the chain, only the lambda's parameter, itself under any number of casts to a type the parameter's type is assignable to. A cast is a `Convert`, `ConvertChecked` or `TypeAs` node.
- **What is rejected:** a static property, a field, a method call, an indexer, a cast inside the chain, a cast of the parameter to any other type, and a captured variable.
- **Order of the checks in `ForPath`:** CP-06, then SD-02, then SD-01, then SD-09 after the options run.
- **Exact messages** are asserted with `.Which.Message.Should().Be(...)`. A throwing profile configures in a method of `RejectedPathProfile`, as `PathDeclarationTests` does.
- **Commits** are signed, staged by path, and start `#53`.
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **An array's length,** `ForPath(d => d.Items.Length, …)`. The compiler writes `Length` as an `ArrayLength` node, which today's code unwraps as if it were a cast and reads as the path `Items`. Expected: CP-06's exception. Pinned by Task 1.
2. **An array element,** `ForPath(d => d.BoxArray[0].City, …)`, an `ArrayIndex` node rather than an indexer call. Expected: CP-06's exception. Pinned by Task 1.
3. **An `as` cast of the parameter to an interface it implements,** `ForPath(d => (d as IHasShipping)!.Shipping.City, …)`. Expected: accepted, and `Map` sets `City`. Pinned by Task 1.
4. **A path of one property,** `ForPath(d => d.Shipping, …)`. Expected: accepted, and `Map` sets `Shipping`, as in 0.5.0. Pinned by Task 1.
5. **`Value` of a nullable struct on the path,** `d => d.MaybePoint!.Value.X`. `Value` is an instance property, so the path is accepted and SD-02 rejects it as in 0.5.0. Expected: SD-02's message. Pinned by the existing `ForPath_rejects_a_nullable_struct_that_holds_the_leaf`, which must keep passing.

---

### Task 1: `ForPath` checks the shape of its path (CP-06)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/ReflectionHelper.cs` (`GetMemberPath` becomes `TryGetMemberPath`)
- Modify: `src/Maviray.Mapper/Internal/MappingExpression.cs` (`ForPath`)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForPath`'s summary, `destinationPath` and `<exception>` docs)
- Test: `tests/Maviray.Mapper.Tests/PathDeclarationTests.cs`

**Interfaces:**
- Produces: `public static bool TryGetMemberPath(LambdaExpression expression, [NotNullWhen(true)] out IReadOnlyList<PropertyInfo>? path)` in `ReflectionHelper`. The path is in order from the destination, as `GetMemberPath` returns it today.

- [ ] **Step 1: Write the failing tests**

In `PathDeclarationTests`, with `Box { string? City; int Zip }`, `ShapeDest { object? Loose; Box? Shipping; List<Box> Boxes; Box[] BoxArray; int[] Items; Box GetShipping() }`, and a public field `Box? ShippingField` (with the `CA1051` pragma `MemberValidationTests` uses):
- `ForPath_rejects_a_cast_inside_the_path`: `d => ((Box)d.Loose!).City`. `ArgumentException`, `Message` exactly `ForPath 'd => Convert(d.Loose, Box).City' must be a chain of properties starting at the destination, such as d => d.Shipping.City. (Parameter 'destinationPath')`, `ParamName` `destinationPath`.
- One test each, asserting the message with that test's expression `ToString()` and the parameter name:
  - `ForPath_rejects_a_static_property`: `d => StaticBoxes.Box.City`, with a private static class holding `Box Box { get; } = new();`.
  - `ForPath_rejects_a_field`: `d => d.ShippingField!.City`.
  - `ForPath_rejects_a_method_call`: `d => d.GetShipping().City`.
  - `ForPath_rejects_an_indexer`: `d => d.Boxes[0].City`.
  - `ForPath_rejects_an_array_element` (Review Focus 2): `d => d.BoxArray[0].City`.
  - `ForPath_rejects_an_array_length` (Review Focus 1): `d => d.Items.Length`.
  - `ForPath_rejects_a_cast_of_the_destination_to_a_derived_type`: on `CreateMap<Src, BaseDest>()`, `d => ((DerivedDest)d).Shipping!.City`.
  - `ForPath_rejects_a_captured_variable`: `d => other.Shipping!.City`, where `other` is a local `BoxDest`.
- `ForPath_accepts_a_cast_of_the_destination_to_an_interface_it_implements`: `InterfaceDest : IHasShipping`, with `IHasShipping { Box Shipping { get; } }` and `Box Shipping { get; } = new();`, and `d => ((IHasShipping)d).Shipping.City`. `Map` sets `City` to `"Oslo"`.
- `ForPath_accepts_an_as_cast_of_the_destination` (Review Focus 3): `d => (d as IHasShipping)!.Shipping.City`. The same.
- `ForPath_accepts_a_path_written_in_a_generic_helper`: `static void MapCity<T>(IMappingExpression<Src, T> map) where T : IHasShipping => map.ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City));`, called for `InterfaceDest`. The same.
- `ForPath_accepts_a_cast_around_the_whole_body`: `ForPath<object>(d => d.Shipping!.Zip, o => o.MapFrom(s => 5))`. `Map` sets `Zip` to `5`.
- `ForPath_accepts_a_path_of_one_property` (Review Focus 4): `d => d.Shipping`, `o => o.MapFrom(s => s)`. `Map` sets `Shipping.City` by convention.

- [ ] **Step 2: Run them to see them fail**

Filter `PathDeclarationTests`. Expected: the nine rejection tests fail. A field and a captured variable throw today's message, `ParamName` `expression`. The other seven are accepted. The five acceptance tests pass, and so do the existing tests.

- [ ] **Step 3: Implement**

- **`TryGetMemberPath`:** unwrap one cast around the body. Walk `MemberExpression`s whose member is a `PropertyInfo` and whose `Expression` isn't `null`, collecting the properties. Then unwrap the casts whose `Type.IsAssignableFrom` the parameter's type. Succeed only when what remains is `expression.Parameters[0]` and at least one property was collected.
- **`ForPath`:** throws CP-06's exception when `TryGetMemberPath` fails, before the SD-02 and SD-01 checks.
- **`ForPath`'s docs:** the summary and `destinationPath` say "a chain of properties starting at the destination". The `<exception>` names what is rejected, as Global Constraints lists it.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`. `ForPath_rejects_a_nullable_struct_that_holds_the_leaf` still passes (Review Focus 5).

- [ ] **Step 5: Commit**

Stage the four files by path, then commit `#53 reject a ForPath whose path doesn't start at the destination`.

### Task 2: The skill (CP-12), the log and the index

**Files:**
- Modify: `plugins/maviray-mapper/skills/maviray-mapper/references/behaviour.md`, `references/api.md`
- Create: `docs/releases/0.6.0/execution-logs/2026-12-15-issue-53-forpath-paths.md`
- Modify: `docs/releases/0.6.0/README.md`
- Test bed: `$TB`, the folder `skill-testbed` in the session's scratchpad, never inside the repository

**Interfaces:**
- Consumes: Task 1's message.

- [ ] **Step 1: Write the samples first**

Pack both packages from this branch into `$TB/feed` with the next `0.6.0-local.N`. In `$TB/samples`, add a check that a cast inside the path and a method call throw CP-06's message, and that a cast of the destination to an interface it implements maps. Run: `dotnet run -c Release` in `$TB/samples`. Expected: `all samples passed`.

- [ ] **Step 2: Update the skill**

- **`behaviour.md`:** "When `ForPath` fails" gains, under "When it is declared", a path that isn't a chain of properties starting at the destination, with CP-06's message quoted. The error table's `ArgumentException` row names it.
- **`api.md`:** the `ForPath` row states the rule.

- [ ] **Step 3: Check the skill**

- **Samples:** `python check_skill_samples.py <skill folder> $TB/samples`. Expected: no block missing.
- **Manifest:** `claude plugin validate plugins/maviray-mapper` passes.

- [ ] **Step 4: Write the log and the index row**

The log records the task's commits and test results, the rulings and the final review. The index row for #53 becomes "In review", with links to this plan and the log.

- [ ] **Step 5: Commit**

Stage the skill files, the log and the index by path, then commit `#53 keep the skill in step with the path check`.
