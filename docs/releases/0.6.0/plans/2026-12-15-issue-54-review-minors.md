# Issue 54: Close the minor findings from #46's review. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the messages write types as C# does and say why an object can't be created, a `ForMember` that gives no value is reported as such, the order of the validation lines is pinned, and the docs say "a type without a public parameterless constructor" where they meant it.

**Architecture:**
- **Type names:** a new internal helper writes a type as C# does. `ObjectMapper`'s `ForPath` messages and `AssertConfigurationIsValid`'s lines use it (CP-07).
- **Can't create:** `ObjectMapper.CreateIntermediate` gives the first reason that applies (CP-08).
- **Gives no value:** `TypeMapFactory` records a `ForMember` with neither `MapFrom` nor `Ignore`, on a member with a setter and no source member, as a sixth kind of error. `AssertConfigurationIsValid` lists it last (CP-09, CP-11).
- **Docs:** the XML docs and the Claude Code skill (CP-10, CP-12).

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Constructor members and paths](../specs/2026-12-15-constructor-members-and-paths-design.md), decisions CP-07 to CP-11 and #54's part of CP-12. The minor findings are in [#46's log](../../0.5.0/execution-logs/2026-12-14-issue-46-no-silent-drops.md).

**Before you start:**
- **Branch:** `feature/54-review-minors`, cut from `develop` after #53's pull request has merged. #52 and this issue both edit `TypeMapFactory`, `AssertConfigurationIsValid` and the skill's error table.
- **Suite:** as `develop` has it after #53, `0 Warning(s)`.
- **This plan:** committed on #52's branch, with the index's #54 row linking it, as `#54 plan the review's minor findings`. It reaches `develop` with #52.

## Global Constraints

- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. The core package references nothing.
- **No public API is added or removed.** Only messages, one validation rule and docs change.
- **Type names (CP-07):** `Env?` for `Nullable<Env>`; `Wrapper<Box>` for a generic type, its arguments written by the same rule and joined with `, `; `Box[]` for an array, its element written by the same rule; `Type.Name` for any other type, including a generic type whose name has no backtick. They apply to:
  - the `ForPath` messages that `ObjectMapper` throws (SD-04, SD-10): the map's types, the type it can't create, and the class it names for a constructor;
  - the prefix `{Source} -> {Destination}: ` of every line of `AssertConfigurationIsValid`.
- **The messages are the spec's, word for word:**
  - CP-08: `Can't map Order to OrderShippingDto: ForPath 'dto => dto.Shipping.City' needs Shipping, which is null, and the mapper can't create ShippingRecord: it has no public parameterless constructor. Map Shipping with ForMember and a map for ShippingRecord instead.` The reasons, in the order they are checked: `it is an interface`, `it is abstract`, `it is a nullable struct`, `it has no public parameterless constructor`. SD-10's advice after the reason is unchanged.
  - CP-09, one line of the list: `{Source} -> {Destination}: ForMember gives no value for [{names}]`, names joined with `, ` in declaration order.
- **Line order (CP-11):** unmapped; `ForCtorParam` names no constructor parameter; `ForMember` names members the map can't set; `ForMember` and `ForCtorParam` both configure; constructor parameters with no value; `ForMember` gives no value. Lines are grouped by kind, then by map.
- **Exact messages** are asserted with `.Which.Message.Should().Be(...)`.
- **Commits** are signed, staged by path, and start `#54`.
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **A jagged array in a type name,** `Wrapper<Box[][]>`. Expected: written `Wrapper<Box[][]>`, not `Wrapper<Box[]>[]` or `Box[][]` alone. Pinned by Task 1.
2. **An abstract type without a public parameterless constructor,** `abstract record ShippingBaseRecord(string? City)`. Expected: "it is abstract", the first reason that applies. Pinned by Task 2.
3. **A `ForMember` with empty options,** `ForMember(d => d.Missing, o => { })`, on a settable member with no source member. Expected: "gives no value", not "unmapped". Pinned by Task 3.
4. **A `Condition` alone on a get-only member with no constructor parameter.** Expected: "ForMember names members the map can't set", not "gives no value", because the map has no setter to give a value through. Pinned by Task 3.
5. **Two maps with errors of different kinds.** Expected: lines grouped by kind first, so the second map's unmapped line comes before the first map's "can't set" line. Pinned by Task 3.

---

### Task 1: Messages write types as C# does (CP-07)

**Files:**
- Create: `src/Maviray.Mapper/Internal/TypeNames.cs`
- Modify: `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`CreateIntermediate`, `NullIntermediate`)
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (`AssertConfigurationIsValid`)
- Test: `tests/Maviray.Mapper.Tests/TypeNameTests.cs` (new)

**Interfaces:**
- Produces: `internal static class TypeNames` with `public static string Of(Type type)`. Task 2 uses it for the reason's type.

- [ ] **Step 1: Write the failing tests**

In `TypeNameTests`, with `Src { string? City }`, `Wrapper<T> { T? Value { get; set; } }` and `Pair<TFirst, TSecond> { TFirst? First; TSecond? Second }`:
- `AssertConfigurationIsValid_writes_a_nested_type_name_as_CSharp_does`: `CreateMap<Src, Wrapper<int?[]>>()`. Exactly `Invalid("Src -> Wrapper<Int32?[]>: unmapped destination members [Value]")`.
- `AssertConfigurationIsValid_separates_generic_arguments_with_a_comma`: `CreateMap<Src, Pair<Box, int?>>()`. The line starts `Src -> Pair<Box, Int32?>: `.
- `AssertConfigurationIsValid_writes_a_jagged_array_as_CSharp_does` (Review Focus 1): `CreateMap<Src, Wrapper<Box[][]>>()`. The line starts `Src -> Wrapper<Box[][]>: `.
- `Map_writes_a_generic_destination_as_CSharp_does`: `Holder<T> { Box? Shipping { get; } T? Extra { get; set; } }`, `CreateMap<Src, Holder<Box>>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City))`. `Map` throws exactly `Can't map Src to Holder<Box>: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no setter. Create Shipping in Holder<Box>'s constructor.`

- [ ] **Step 2: Run them to see them fail**

Filter `TypeNameTests`. Expected: all four fail, with names such as ``Wrapper`1``.

- [ ] **Step 3: Implement**

`TypeNames.Of` follows Global Constraints. `NullIntermediate` and `CreateIntermediate` write the map's types, the declaring class and the type they can't create with it. `AssertConfigurationIsValid` builds every line's prefix with it, in one helper that the kinds share.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the four files by path, then commit `#54 write types in messages as C# does`.

### Task 2: "Can't create" says why (CP-08)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`CreateIntermediate`)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForPath`'s remarks, CP-10)
- Test: `tests/Maviray.Mapper.Tests/PathCreationTests.cs`

**Interfaces:**
- Consumes: Task 1's `TypeNames.Of`.

- [ ] **Step 1: Update the tests and write the new ones**

In `PathCreationTests`:
- The messages that say `can't create a {Type}.` become `can't create {Type}: {reason}.`: `RECORD_MESSAGE`, which two tests assert, and the SD-10 test that advises `Shipping.Address`, with `ShippingRecord` and `it has no public parameterless constructor`; the abstract test, with `ShippingBase` and `it is abstract`.
- `Map_throws_when_the_null_object_is_an_interface`: `IShip? Shipping { get; set; }`, `IShip { string? City { get; set; } }`. Exactly `Can't map Src to InterfaceDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null, and the mapper can't create IShip: it is an interface. Map Shipping with ForMember and a map for IShip instead.`
- `Map_throws_when_the_null_object_is_a_nullable_struct`: `Envelope? MaybeEnv { get; set; }`, a struct `Envelope { Box? Payload { get; set; } }`, and `d => d.MaybeEnv!.Value.Payload!.City`. Exactly `Can't map Src to NullableEnvDest: ForPath 'd => d.MaybeEnv.Value.Payload.City' needs MaybeEnv, which is null, and the mapper can't create Envelope?: it is a nullable struct. Map MaybeEnv with ForMember and a map for Envelope? instead.`
- `Map_gives_the_first_reason_that_applies` (Review Focus 2): `abstract record ShippingBaseRecord(string? City)`. The message says `can't create ShippingBaseRecord: it is abstract.`

- [ ] **Step 2: Run them to see them fail**

Filter `PathCreationTests`. Expected: seven tests fail on the article and the missing reason: the four whose messages changed and the three new ones. The others pass.

- [ ] **Step 3: Implement**

`CreateIntermediate` checks the four reasons in order and throws CP-08's message with the first that applies. The reason is built only when it throws, so `ForPath_allocates_nothing_beyond_the_object_it_creates` keeps passing. `ForPath`'s remarks say "a type without a public parameterless constructor, such as a positional record" where they say "a record".

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the three files by path, then commit `#54 say why the mapper can't create an object on a path`.

### Task 3: A `ForMember` that gives no value, and the order of the lines (CP-09, CP-11)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/TypeMap.cs`, `src/Maviray.Mapper/Internal/TypeMapFactory.cs`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (`AssertConfigurationIsValid` and its summary)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForMember`'s remarks, CP-10)
- Test: `tests/Maviray.Mapper.Tests/MemberValidationTests.cs`

**Interfaces:**
- Produces: `public IReadOnlyList<string> MembersGivingNoValue { get; set; } = Array.Empty<string>();` on `TypeMap`.

- [ ] **Step 1: Write the failing tests**

In `MemberValidationTests`:
- `A_member_reported_as_unmapped_is_not_reported_again` becomes `A_Condition_alone_gives_no_value`: the same profile. Exactly `Invalid("Src -> MissingDest: ForMember gives no value for [Missing]")`.
- `Empty_options_give_no_value` (Review Focus 3): `ForMember(d => d.Missing, o => { })`. The same line.
- `A_Condition_alone_on_a_ForPath_root_gives_no_value`: `PathRootDest { Box? Shipping { get; set; } }`, `ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City))` and `ForMember(d => d.Shipping, o => o.Condition(s => true))`. Exactly `Invalid("Src -> PathRootDest: ForMember gives no value for [Shipping]")`.
- `A_Condition_alone_on_a_member_the_source_has_is_valid`: `Condition` on a settable `City`.
- `A_Condition_alone_on_a_get_only_member_is_one_the_map_cant_set` (Review Focus 4): `GetOnlyDest` with `Condition(s => true)` on `Town`. The line is `… ForMember names members the map can't set [Town]`.
- `ForMember_on_a_get_only_member_is_reported_when_the_map_uses_the_parameterless_constructor`: `TwoCtorTownDest` with a parameterless constructor, a constructor `(string? town)` and a get-only `Town`, and `ForMember(d => d.Town, o => o.MapFrom(s => s.City))`. Exactly `Invalid("Src -> TwoCtorTownDest: ForMember names members the map can't set [Town]")`.
- `AssertConfigurationIsValid_lists_each_kind_in_order`: one map, `CreateMap<Src, AllKindsDest>()`, where `AllKindsDest` has a constructor `(string? town, int zip)`, get-only `Town`, `Zip` and `Code`, and settable `Missing` and `Note`. It declares `ForCtorParam("town", …)`, `ForCtorParam("nothere", …)`, `ForMember` with `MapFrom` on `Town` and `Code`, and `ForMember(d => d.Note, o => o.Condition(s => true))`. Exactly `Invalid` of these six lines, joined with `Environment.NewLine`:
  - `Src -> AllKindsDest: unmapped destination members [Missing]`
  - `Src -> AllKindsDest: ForCtorParam names no constructor parameter [nothere]`
  - `Src -> AllKindsDest: ForMember names members the map can't set [Code]`
  - `Src -> AllKindsDest: ForMember and ForCtorParam both configure [Town]`
  - `Src -> AllKindsDest: constructor parameters with no value [zip]`
  - `Src -> AllKindsDest: ForMember gives no value for [Note]`
- `AssertConfigurationIsValid_groups_the_lines_by_kind` (Review Focus 5): one configuration from `UnsettableProfile` and then a profile with a bare `CreateMap<Src, MissingDest>()`. Exactly `Invalid` of the `MissingDest` unmapped line, then the `UnsettableDest` "can't set" line.

- [ ] **Step 2: Run them to see them fail**

Filter `MemberValidationTests`. Expected: the three "gives no value" tests and the order test fail. The other four pass.

- [ ] **Step 3: Implement**

In `Compile`'s destination loop, a member with a setter, no constructor parameter and no resolver, that has a `ForMember` which isn't ignored, goes to `MembersGivingNoValue` instead of `unmapped`. It also joins `applied`, so it isn't reported as a member the map can't set. `AssertConfigurationIsValid` adds the kind last, and its summary names it. `ForMember`'s remarks say "a parameter of the constructor the map uses", with the example of a get-only member whose class also has a parameterless constructor, and that a `Condition` alone on a `ForPath` root belongs on the `ForPath`.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the five files by path, then commit `#54 report a ForMember that gives no value and pin the order of the lines`.

### Task 4: The skill (CP-10, CP-12), the log and the index

**Files:**
- Modify: `plugins/maviray-mapper/skills/maviray-mapper/references/behaviour.md`, `references/api.md`, `SKILL.md`
- Create: `docs/releases/0.6.0/execution-logs/2026-12-15-issue-54-review-minors.md`
- Modify: `docs/releases/0.6.0/README.md`
- Test bed: `$TB`, the folder `skill-testbed` in the session's scratchpad, never inside the repository

**Interfaces:**
- Consumes: the messages of Tasks 1 to 3.

- [ ] **Step 1: Write the samples first**

Pack both packages from this branch into `$TB/feed` with the next `0.6.0-local.N`. In `$TB/samples`, the checks that quote "can't create a …" quote CP-08's message instead, and new checks pin the "gives no value" line and one generic type name. Run: `dotnet run -c Release` in `$TB/samples`. Expected: `all samples passed`.

- [ ] **Step 2: Update the skill**

- **`behaviour.md`:**
  - "When `ForPath` fails" and the paragraph after it say "a type without a public parameterless constructor, such as a positional record" where they say "record", and quote CP-08's message and SD-10's advice with the reason;
  - the error table's "Mapping configuration is invalid" row says "a parameter of the constructor the map uses" and quotes the "gives no value" line.
- **`api.md`:** the `ForMember` and `AssertConfigurationIsValid` rows follow.
- **`SKILL.md`:** the common-mistakes rows for a `null` record on a path and for a get-only `ForMember` follow CP-10. A new row: a `Condition` alone on a `ForPath` root, with the fix of putting it on the `ForPath`.

- [ ] **Step 3: Check the skill**

- **Samples:** `python check_skill_samples.py <skill folder> $TB/samples`. Expected: no block missing.
- **Description:** still starts "Use when" and stays under 1,024 characters.
- **Manifest:** `claude plugin validate plugins/maviray-mapper` passes.
- **Wording:** `grep -rn "record" plugins/maviray-mapper/skills/maviray-mapper` shows no "record" left that means "no public parameterless constructor".

- [ ] **Step 4: Write the log and the index row**

The log records each task's commits and test results, the rulings and the final review. The index row for #54 becomes "In review", with links to this plan and the log.

- [ ] **Step 5: Commit**

Stage the skill files, the log and the index by path, then commit `#54 keep the skill in step with the messages`.
