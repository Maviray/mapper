# Issue 46: Fail loudly where ForPath and ForMember drop a value. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** every configuration in the design's table fails, when it is declared, in `AssertConfigurationIsValid` or while mapping, with the design's message, and the configurations that work today keep working.

**Architecture:**
- **When it is declared:** `MappingExpression.ForPath` checks the path before its options run (SD-02, then SD-01) and the options after they run (SD-09).
- **Validation:** `TypeMapFactory` records on the `TypeMap` the `ForMember` members the built map doesn't set, and `AssertConfigurationIsValid` lists them as a third kind of error (SD-03).
- **While mapping:** `ObjectMapper.ApplyPath` throws where it skips today (SD-04). `PathMap` carries the `ForPath` expression's text for the message.
- **Docs:** the XML docs (SD-05) and the Claude Code skill (SD-06).

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0. The skill's test bed uses Microsoft.EntityFrameworkCore.InMemory 10.0.0.

**Spec:** [No silent drops](../specs/2026-12-14-no-silent-drops-design.md), decisions SD-01 to SD-06 and SD-09. SD-07, the README, is done on `release/v0.5.0`. SD-08 is #47.

**Before you start:**
- **Branch:** `feature/46-no-silent-drops`. Its first commit holds the design and the 0.5.0 index.
- **Suite:** 169 tests across the two test projects.
- **This plan:** commit it on its own, as `#46 plan the checks for values that are dropped silently`, before Task 1.

## Global Constraints

- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. The core package references nothing, and `LibraryAssemblyTests` keeps passing.
- **No public API is added or removed.** Only behaviour, messages and docs change.
- **The messages are the spec's, word for word.** With the test types below:
  - SD-01: `ForPath can't set City in 'd => d.Shipping.City': it has no setter.`
  - SD-02: `ForPath can't set X in 'd => d.Point.X': Point is a struct, so the value would be set on a copy. Map Point with ForMember and a map for its type instead.`
  - SD-09: `ForPath 'd => d.Shipping.City' needs MapFrom or Ignore.`
  - SD-03, one line of the list: `{Source} -> {Destination}: ForMember names members the map can't set [{names}]`, names joined with `, ` in declaration order.
  - SD-04, no setter: `Can't map {S} to {D}: ForPath '{expression}' needs {Property}, which is null and has no setter. Create {Property} in {D}'s constructor.`
  - SD-04, inside a struct: `Can't map {S} to {D}: ForPath '{expression}' needs {Property}, which is null inside a copy of the struct {StructProperty}, so an object created for it would be lost. Map {StructProperty} with ForMember and a map for its type instead.`
  - SD-04, can't create: `Can't map {S} to {D}: ForPath '{expression}' needs {Property}, which is null, and the mapper can't create a {Type}. Map {Property} with ForMember and a map for {Type} instead.`
- **The names in messages:** types are `Type.Name`. Properties are the property's `Name`. `{StructProperty}` is the property of struct type nearest above the `null` one. The expression is the `ForPath` lambda's `ToString()`.
- **`ArgumentException`s** carry the parameter name, `destinationPath` for SD-01 and SD-02 and `pathOptions` for SD-09, so `Message` ends with ` (Parameter '…')`. Tests assert `.Which.Message` and `.Which.ParamName`.
- **Exact messages** are asserted with `.Which.Message.Should().Be(...)`, because `WithMessage` ignores case.
- **Tests:** private nested fixtures, AwesomeAssertions, and sentence names. `FromAssemblies` creates every profile in the test assembly, so a profile whose declaration throws configures in a `Configure()` method, as `MemberSelectionTests.NestedMemberProfile` does.
- **Commits** are signed, staged by path, and start `#46`.
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **A nullable struct that holds the leaf,** `ForPath(d => d.MaybePoint!.Value.X, …)`. Expected: SD-02's exception, naming `Value`, the property that holds `X`. Pinned by Task 1.
2. **A record the destination creates itself,** `public ShippingRecord Shipping { get; } = new(null);`, with `ForPath(d => d.Shipping.City, …)` and an `init` `City`. Expected: `City` is set and nothing throws. Pinned by Task 3.
3. **`ForMember` on a get-only member whose constructor parameter differs only in case,** `Town` and `town`. Expected: valid, and the value is passed to the constructor. Pinned by Task 2.
4. **`ForMember(…, o => o.Ignore())` on a get-only member.** Expected: valid, because nothing was asked of the map. Pinned by Task 2.
5. **`Map(source, existing)` onto a destination whose nested object is `null` and can't be created.** Expected: SD-04's exception, as for a new destination. Pinned by Task 3.

---

### Task 1: `ForPath` checks its path and options (SD-01, SD-02, SD-09)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/MappingExpression.cs` (`ForPath`)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForPath`'s `<exception>`)
- Test: `tests/Maviray.Mapper.Tests/PathDeclarationTests.cs` (new)

**Interfaces:**
- Produces: nothing other tasks call. Task 3 relies on SD-01 and SD-02: by the time a path is mapped, its leaf has a setter and its leaf's holder isn't a struct.

- [ ] **Step 1: Write the failing tests**

In `PathDeclarationTests`, each throwing profile configures in `Configure()`:
- `ForPath_rejects_a_leaf_without_a_setter`: `ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City))` where `City` is `public string? City => null;`. Throws `ArgumentException` with SD-01's message, `ParamName` `destinationPath`.
- `ForPath_rejects_a_leaf_without_a_setter_even_when_ignored`: the same path with `o => o.Ignore()`. Same exception.
- `ForPath_rejects_a_struct_that_holds_the_leaf`: `ForPath(d => d.Point.X, o => o.MapFrom(s => 7))`, `Point` a struct with `int X { get; set; }`. SD-02's message.
- `ForPath_rejects_a_nullable_struct_that_holds_the_leaf` (Review Focus 1): `ForPath(d => d.MaybePoint!.Value.X, …)`. Message: `ForPath can't set X in 'd => d.MaybePoint.Value.X': Value is a struct, so the value would be set on a copy. Map Value with ForMember and a map for its type instead.`
- `ForPath_reports_the_struct_before_a_missing_setter`: a struct whose `X` is `int X => 0`. SD-02's message, not SD-01's.
- `ForPath_rejects_options_without_MapFrom_or_Ignore`: `o => o.Condition(s => true)`. SD-09's message, `ParamName` `pathOptions`.
- `ForPath_rejects_empty_options`: `o => { }`. Same message.
- `ForPath_accepts_private_and_init_leaf_setters`: one map with two paths to `{ get; private set; }` and `{ get; init; }` leaves. `Map` sets both to `"Oslo"`.
- `ForPath_accepts_a_leaf_whose_private_setter_is_declared_on_a_base_class`: `City { get; private set; }` on a base of the nested type. `Map` sets it.
- `ForPath_through_a_struct_whose_next_object_exists_sets_the_value`: `d => d.Env.Payload.City`, `Env` a struct property initialised as `new Envelope { Payload = new Box() }`. `Map` gives `Env.Payload.City == "Oslo"`.

- [ ] **Step 2: Run them to see them fail**

Run the test command with `--filter "FullyQualifiedName~PathDeclarationTests"`.
Expected: the seven rejection tests fail (no exception is thrown). The three acceptance tests pass, because they pin behaviour that exists.

- [ ] **Step 3: Implement the checks in `MappingExpression.ForPath`**

After `ReflectionHelper.GetMemberPath`: when the path has two or more properties and `path[^2].PropertyType.IsValueType`, throw SD-02's `ArgumentException`. Then, when `!path[^1].CanWrite`, throw SD-01's. After `pathOptions` runs, when the configuration is neither `Ignored` nor has a `ValueResolver`, throw SD-09's. Add `<exception cref="ArgumentException">` to `ForPath` in `IMappingExpression.cs`, naming the three cases.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

`git add src/Maviray.Mapper/Internal/MappingExpression.cs src/Maviray.Mapper/IMappingExpression.cs tests/Maviray.Mapper.Tests/PathDeclarationTests.cs`, then commit `#46 reject a ForPath that can never set its value`.

### Task 2: `AssertConfigurationIsValid` reports a `ForMember` the map can't set (SD-03)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/TypeMap.cs`, `src/Maviray.Mapper/Internal/TypeMapFactory.cs`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (`AssertConfigurationIsValid` and its summary)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForMember`'s docs)
- Test: `tests/Maviray.Mapper.Tests/MemberValidationTests.cs` (new)

**Interfaces:**
- Produces: `public IReadOnlyList<string> UnsettableMembers { get; set; } = Array.Empty<string>();` on `TypeMap`.

- [ ] **Step 1: Write the failing tests**

In `MemberValidationTests`, with `Src { string? City }`:
- `AssertConfigurationIsValid_reports_ForMember_on_a_get_only_property_and_a_field`: `ForMember(d => d.Town, …)` on `string? Town { get; }`, then `ForMember(d => d.Code, …)` on a public field. The message is exactly `"Mapping configuration is invalid:" + Environment.NewLine + "Src -> UnsettableDest: ForMember names members the map can't set [Town, Code]"`.
- `AssertConfigurationIsValid_reports_ForMember_whose_setter_is_private_to_a_base_class`: `Id { get; private set; }` declared on a base class. The line ends `[Id]`.
- `AssertConfigurationIsValid_reports_ForMember_on_a_get_only_property_with_ConstructUsing`: the get-only `Town`, a constructor `(string town)`, and `ConstructUsing(s => new … ("x"))`. The line ends `[Town]`.
- `ForMember_feeding_a_constructor_parameter_is_valid` (Review Focus 3): get-only `Town` and a constructor `(string town)`. Valid, and `Map` gives the mapped town.
- `Ignored_ForMember_on_a_get_only_property_is_valid` (Review Focus 4).
- `A_map_with_ConvertUsing_is_not_checked`: `ForMember` on a get-only member plus `ConvertUsing`. Valid.
- `A_member_reported_as_unmapped_is_not_reported_again`: `ForMember(d => d.Missing, o => o.Condition(s => true))` on a settable member with no source member. The message holds only the unmapped line, `[Missing]`.

- [ ] **Step 2: Run them to see them fail**

Filter `MemberValidationTests`. Expected: the three reporting tests fail (no exception). The other four pass.

- [ ] **Step 3: Implement**

In `TypeMapFactory`, after the destination loop: `UnsettableMembers` is the names of `configuration.Members` that aren't `Ignored`, in declaration order, minus the property maps' destination names, the constructor parameter names and the unmapped members, all compared case-insensitively. A `ConvertUsing` map returns before this, so it stays empty. In `AssertConfigurationIsValid`, add the third kind after the existing two, with SD-03's line, and name it in the summary. `ForMember`'s docs gain a sentence: `AssertConfigurationIsValid` reports a member the map can't set.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`. If an existing profile in either test project is now reported, the profile is fixed only if it was wrong; a test that relied on the silent drop is a finding to record in the log.

- [ ] **Step 5: Commit**

Stage the five files by path, then commit `#46 report a ForMember the map can't set`.

### Task 3: `Map` throws when `ForPath` meets a `null` object it can't create (SD-04)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/PathConfiguration.cs`, `TypeMapConfiguration.cs` (`AddPath`), `PathMap.cs`, `TypeMapFactory.cs` (`BuildPathMaps`), `MappingExpression.cs` (passes the text)
- Modify: `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`ApplyPath` and its caller)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForPath`'s remarks)
- Test: `tests/Maviray.Mapper.Tests/PathCreationTests.cs` (new)

**Interfaces:**
- Consumes: Task 1's guarantee that the leaf has a setter and isn't held by a struct.
- Produces: `public string Expression { get; }` on `PathConfiguration` and `PathMap`, the `ForPath` lambda's `ToString()`. `AddPath(IReadOnlyList<PropertyInfo> path, string expression)`.

- [ ] **Step 1: Write the failing tests**

In `PathCreationTests`, with `Src { string? City }` and the path `d => d.Shipping.City` unless named:
- `Map_throws_when_the_null_object_has_no_setter`: `Box? Shipping { get; }` on `GetOnlyDest`. `InvalidOperationException`: `Can't map Src to GetOnlyDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no setter. Create Shipping in GetOnlyDest's constructor.`
- `Map_throws_when_the_null_object_is_a_record`: `ShippingRecord? Shipping { get; set; }`, `record ShippingRecord(string? City)`. `Can't map Src to RecordDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null, and the mapper can't create a ShippingRecord. Map Shipping with ForMember and a map for ShippingRecord instead.`
- `Map_throws_when_the_null_object_is_abstract`: an abstract `ShippingBase` with a public parameterless constructor. The same message with `ShippingBase` and `AbstractDest`.
- `Map_throws_when_the_null_object_is_inside_a_struct_copy`: `d => d.Env.Payload.City`, `Envelope Env { get; set; }` a struct whose `Box? Payload` is `null`. `Can't map Src to EnvDest: ForPath 'd => d.Env.Payload.City' needs Payload, which is null inside a copy of the struct Env, so an object created for it would be lost. Map Env with ForMember and a map for its type instead.`
- `Map_reports_the_missing_setter_first`: `ShippingRecord? Shipping { get; }`. The no-setter message.
- `Map_onto_an_existing_destination_throws_the_same` (Review Focus 5): `Map(new Src(), new RecordDest())` gives the record message.
- `A_false_Condition_skips_the_path_before_it_is_walked`: the record path with `Condition(s => false)`. No exception, `Shipping` is `null`.
- `ForPath_fills_a_get_only_object_the_destination_creates`: `Box Shipping { get; } = new();`. `City` is `"Oslo"`.
- `ForPath_fills_a_record_the_destination_creates` (Review Focus 2): `ShippingRecord Shipping { get; } = new(null);` with `init` `City`. `City` is `"Oslo"`.

- [ ] **Step 2: Run them to see them fail**

Filter `PathCreationTests`. Expected: the six throwing tests fail: no exception, or for the abstract type the runtime's own exception from creating it. The three others pass.

- [ ] **Step 3: Implement**

`ForPath` passes `destinationPath.ToString()` to `AddPath`, and `BuildPathMaps` copies it into `PathMap`. `ApplyPath` takes the `TypeMap` for the type names. Walking the path, it remembers the nearest property of struct type it has passed. When an object before the leaf is `null`, it throws in this order:
1. the property has no setter;
2. a struct property came before it;
3. its type is abstract, an interface, or has no public parameterless constructor.

Otherwise it creates the object as today. The leaf's `CanWrite` check goes, because Task 1 rejects such a leaf. `ForPath`'s remarks say when a `null` object on the path is created and that `Map` throws otherwise.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the changed files by path, then commit `#46 throw when ForPath meets a null object it can't create`.

### Task 4: The skill (SD-06), the log and the index

**Files:**
- Modify: `plugins/maviray-mapper/skills/maviray-mapper/references/behaviour.md`, `references/api.md`, `SKILL.md`
- Create: `docs/releases/0.5.0/execution-logs/2026-12-14-issue-46-no-silent-drops.md`
- Modify: `docs/releases/0.5.0/README.md`
- Test bed: `$TB`, the folder `skill-testbed` in the session's scratchpad, never inside the repository

**Interfaces:**
- Consumes: the messages of Tasks 1 to 3.

- [ ] **Step 1: Rebuild the test bed and write the samples first**

Rebuild `$TB` as 0.4.1's plan Task 1 describes, with the packages packed from this branch as `0.5.0-local.1`. In `$TB/samples`, beside the 0.4.1 samples:
- a check that each skill statement about `ForPath` and `ForMember` holds: the failing configurations throw with the messages the skill quotes, and the two working ones map;
- the 0.4.1 check that pins the silent skip for a record (in `FixPassChecks.cs`) is replaced by the check that it throws;
- any new C# block the skill will show, compiled and run.

Run: `dotnet run` in `$TB/samples`. Expected: `all samples passed`.

- [ ] **Step 2: Update the skill**

- **`behaviour.md`:**
  - "When `ForPath` creates the nested object" states SD-01, SD-02, SD-04 and SD-09 instead of the silent skip;
  - the error table gains the new messages;
  - the "Same name, any case" line says that a private setter declared on a base class isn't set.
- **`api.md`:** the `ForPath`, `ForMember` and `AssertConfigurationIsValid` rows.
- **`SKILL.md`:** the common-mistakes rows for a record or get-only nested object and for a get-only `ForMember`.

- [ ] **Step 3: Check the skill**

- **Samples:** `python check_skill_samples.py <skill folder> $TB/samples`. Expected: no block missing.
- **Description:** still starts "Use when" and stays under 1,024 characters.
- **Manifest:** `claude plugin validate plugins/maviray-mapper` passes.

- [ ] **Step 4: Write the log and the index row**

The log records each task's commits and test results, the rulings, and anything Task 2's Step 4 found. The index row for #46 becomes "In review" with links to this plan and the log.

- [ ] **Step 5: Commit**

Stage the skill files, the log and the index by path, then commit `#46 keep the skill in step with the checks`.
