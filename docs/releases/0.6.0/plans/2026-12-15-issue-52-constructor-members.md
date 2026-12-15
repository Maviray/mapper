# Issue 52: Honour or report a ForMember on a member the constructor sets. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** `Ignore`, `Condition` and `ForCtorParam` on a member the constructor sets either work as configured or are reported, and mapping onto an existing object writes the members the constructor would have set.

**Architecture:**
- **When it is declared:** `MappingExpression.ForCtorParam` checks its options after they run (CP-05).
- **Compiling a map:** `TypeMapFactory` resolves each constructor argument once, honouring `Ignore` and `Condition` (CP-01, CP-02). It records two new kinds of error on the `TypeMap` (CP-03, CP-04), and a property map for each member the constructor sets that has a setter (CP-14).
- **While mapping:** `ObjectMapper.CreateDestination` evaluates a parameter's condition before computing its value. `ApplyMap` writes the constructor's members through their setters only when it is given an existing object.
- **Docs:** the XML docs of the APIs each task touches, then the Claude Code skill (CP-12).

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Constructor members and paths](../specs/2026-12-15-constructor-members-and-paths-design.md), decisions CP-01 to CP-05, CP-14, and #52's part of CP-12. #53 and #54 have plans of their own. CP-13, the README, is done on `release/v0.6.0`.

**Before you start:**
- **Branch:** `feature/52-constructor-members`. Its first commit holds the design and the 0.6.0 index.
- **Suite:** 205 tests across the two test projects, `0 Warning(s)`.
- **This plan:** commit it with the index's #52 row linking it and the index's Layout listing `plans/`, as `#52 plan the checks for constructor members`, before Task 1.

## Global Constraints

- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. The core package references nothing, and `LibraryAssemblyTests` keeps passing.
- **No public API is added or removed.** Only behaviour, messages and docs change.
- **The messages are the spec's, word for word:**
  - CP-03, one line of the list: `{Source} -> {Destination}: ForMember and ForCtorParam both configure [{names}]`. Each name is the `ForMember`'s, in declaration order.
  - CP-04, one line of the list: `{Source} -> {Destination}: constructor parameters with no value [{names}]`. Each name is the parameter's, as declared, in parameter order.
  - CP-05: `ForCtorParam 'town' needs MapFrom.`, with the parameter name `paramOptions`, so `Message` ends with ` (Parameter 'paramOptions')`.
  - Names in a line are joined with `, `. Types are `Type.Name` until #54 changes them (CP-07).
- **Line order in `AssertConfigurationIsValid`:** the three kinds of 0.5.0, then CP-03, then CP-04. #54 adds the sixth kind and the test that pins the order (CP-11).
- **Matching:** a member and a parameter match when their names are equal ignoring case. "The constructor the map uses" is `TypeMap.Constructor`: none for the parameterless constructor, `ConstructUsing` or `ConvertUsing`.
- **`ForCtorParam` wins while mapping:** when a `ForCtorParam` configures a parameter, a matching `ForMember`'s `MapFrom`, `Condition` and `Ignore` don't apply to it, as in 0.5.0. CP-03 reports the pair.
- **Exact messages** are asserted with `.Which.Message.Should().Be(...)`, because `WithMessage` ignores case.
- **Tests:** private nested fixtures, AwesomeAssertions, sentence names. `FromAssemblies` creates every profile in the test assembly, so a profile whose declaration throws configures in a `Configure()` method, as `PathDeclarationTests` does.
- **Commits** are signed, staged by path, and start `#52`.
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`. One class: add `--project tests/Maviray.Mapper.Tests --filter-class "*<Class>"`.

## Review Focus

1. **`Ignore` on a parameter when the class has two parameterised constructors,** `(string? town)` and `(string? town, string? zip)`, from a source with `Town` and no `Zip`. Expected: the shorter constructor is still used (CP-01). Pinned by Task 2.
2. **A record parameter whose member a `ForPath` fills,** `record ShippedDest(ShippingDto? Shipping)` with `ForPath(d => d.Shipping!.City, …)`. Expected: valid, and `Shipping.City` is set (the spec's anti-goal). Pinned by Task 3.
3. **A parameter whose name differs from its member only in case,** `(int zip)` and `Zip`. Expected: CP-04 reports `[zip]`, as declared. Pinned by Task 3.
4. **`Map(source, existing)` onto a positional record,** whose members have `init` setters. Expected: the members are written (CP-14). Pinned by Task 4.
5. **`Map` to a new object.** Expected: a member the constructor sets isn't written again through its setter. Pinned by Task 4.

---

### Task 1: `ForCtorParam` needs `MapFrom` (CP-05)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/MappingExpression.cs` (`ForCtorParam`)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForCtorParam`'s `<exception>` and `paramOptions` docs)
- Test: `tests/Maviray.Mapper.Tests/CtorParamValidationTests.cs`

**Interfaces:**
- Produces: every `CtorParamConfiguration` that survives declaration has a `ValueResolver`. Task 3 relies on it.

- [ ] **Step 1: Write the failing tests**

In `CtorParamValidationTests`, each throwing profile configures in `Configure()`:
- `ForCtorParam_rejects_options_without_MapFrom`: `ForCtorParam("town", o => { })`. `ArgumentException`, `Message` exactly `ForCtorParam 'town' needs MapFrom. (Parameter 'paramOptions')`, `ParamName` `paramOptions`.
- `ForCtorParam_needs_MapFrom_on_each_call`: `ForCtorParam("town", o => o.MapFrom(s => s.City))`, then `ForCtorParam("town", o => { })`. The same exception.

- [ ] **Step 2: Run them to see them fail**

Filter `CtorParamValidationTests`. Expected: both fail, because nothing is thrown.

- [ ] **Step 3: Implement the check in `MappingExpression.ForCtorParam`**

After `paramOptions` runs, throw when this call set no resolver. Compare `ctorParam.ValueResolver` before and after the options run: each `MapFrom` stores a new delegate, so an unchanged reference means this call didn't call `MapFrom`. `IMappingExpression.ForCtorParam` gains `<exception cref="ArgumentException"><paramref name="paramOptions"/> doesn't call MapFrom.</exception>`, and its `paramOptions` docs say it must call `MapFrom`.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the three files by path, then commit `#52 reject a ForCtorParam without MapFrom`.

### Task 2: `Ignore` and `Condition` on a member the constructor sets (CP-01, CP-02)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/ConstructorParameterMap.cs`, `src/Maviray.Mapper/Internal/TypeMapFactory.cs` (`ResolveConstructor`)
- Modify: `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`CreateDestination`)
- Modify: `src/Maviray.Mapper/IMemberConfigurationExpression.cs` (`Ignore` and `Condition` docs)
- Test: `tests/Maviray.Mapper.Tests/CtorMemberOptionTests.cs` (new)

**Interfaces:**
- Produces:
  - `ConstructorParameterMap(Type parameterType, Func<object, ResolutionContext, object?>? sourceValueResolver, Func<object, bool>? condition, bool hasDefaultValue, object? defaultValue)`, with `public Func<object, bool>? Condition { get; }`.
  - In `TypeMapFactory`: `private static (Func<object, ResolutionContext, object?>? Resolver, Func<object, bool>? Condition) ResolveConstructorArgument(TypeMapConfiguration configuration, IReadOnlyDictionary<string, PropertyInfo> sourceProperties, string parameterName)`. A `ForCtorParam` gives `(its resolver, null)`. Otherwise an ignored `ForMember` gives `(null, null)`. Otherwise it gives `(ResolveSourceValue(member, …), member?.Condition)`. Task 4 calls it.
- Unchanged: `SelectConstructor` and `CanSatisfy` keep calling `ResolveCtorParamValue`, so `Ignore` doesn't change which constructor is used.

- [ ] **Step 1: Write the failing tests**

In `CtorMemberOptionTests`, with `Src { string? Town = "fromTown"; string? City = "fromCity"; int Zip = 5 }` and `TownDest(string? town)` with a get-only `Town`:
- `Ignore_on_a_constructor_member_passes_the_type_default`: `ForMember(d => d.Town, o => o.Ignore())`. `Town` is `null`.
- `Ignore_on_a_constructor_member_passes_the_declared_default`: `TownWithDefault(string? town = "none")`. `Town` is `"none"`.
- `Ignore_on_a_record_member_passes_the_type_default`: `record ZipRecord(int Zip)`. `Zip` is `0`.
- `A_false_Condition_passes_the_default_without_computing_the_value`: `o.Condition(s => false)` and `o.MapFrom(s => Count(s))`, where `Count` increments a counter and returns `"fromCity"`. `Town` is `null` and the counter is `0`.
- `A_true_Condition_passes_the_MapFrom_value`: `Condition(s => true)`, `MapFrom(s => s.City)`. `Town` is `"fromCity"`.
- `A_true_Condition_without_MapFrom_passes_the_source_member`. `Town` is `"fromTown"`.
- `Ignore_does_not_change_which_constructor_is_used` (Review Focus 1): `TwoCtorDest` with `(string? town)` and `(string? town, string? zip)`, each setting `Used` to `"short"` or `"long"`, from `TownOnlySrc { string? Town }`, with `Ignore` on `Town`. `Used` is `"short"` and `Town` is `null`.
- `ForCtorParam_still_wins_over_an_ignored_ForMember`: `ForCtorParam("town", o => o.MapFrom(s => s.City))` with `Ignore` on `Town`. `Town` is `"fromCity"`.
- `ForCtorParam_still_wins_over_a_false_Condition`: the same with `Condition(s => false)`. `Town` is `"fromCity"`.

- [ ] **Step 2: Run them to see them fail**

Filter `CtorMemberOptionTests`. Expected: the three `Ignore_on_…` tests and the false-`Condition` test fail, because the source member is passed. The other five pass: they pin behaviour that exists.

- [ ] **Step 3: Implement**

`ResolveConstructor` builds each `ConstructorParameterMap` from `ResolveConstructorArgument`. `CreateDestination` passes the declared default, else the type default, when the resolver is `null` or the condition returns `false`. It doesn't call the resolver then. `Ignore`'s docs say that a member the constructor sets gets its parameter's default. `Condition`'s docs say that for such a member the condition runs before the constructor, and when it is false the parameter gets its default.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`.

- [ ] **Step 5: Commit**

Stage the five files by path, then commit `#52 honour Ignore and Condition on a member the constructor sets`.

### Task 3: `AssertConfigurationIsValid` reports the conflicts (CP-03, CP-04)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/TypeMap.cs`, `src/Maviray.Mapper/Internal/TypeMapFactory.cs`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs` (`AssertConfigurationIsValid` and its summary)
- Modify: `src/Maviray.Mapper/IMappingExpression.cs` (`ForMember` and `ForCtorParam` docs)
- Test: `tests/Maviray.Mapper.Tests/CtorParamValidationTests.cs`

**Interfaces:**
- Consumes: Task 1's guarantee that every `ForCtorParam` has a resolver.
- Produces, on `TypeMap`:
  - `public IReadOnlyList<string> MembersAlsoConfiguredByForCtorParam { get; set; } = Array.Empty<string>();` (CP-03);
  - `public IReadOnlyList<string> ConstructorParametersWithoutValue { get; set; } = Array.Empty<string>();` (CP-04).

- [ ] **Step 1: Write the failing tests**

In `CtorParamValidationTests`, with `Src { string? City }`, `Invalid(line)` as in `MemberValidationTests`, and each test calling `AssertConfigurationIsValid` on one profile:
- `AssertConfigurationIsValid_reports_ForMember_beside_a_ForCtorParam`: `TownDest(string? town)` with get-only `Town`, `ForCtorParam("town", o => o.MapFrom(s => s.City))` and `ForMember(d => d.Town, o => o.MapFrom(s => s.City))`. Exactly `Invalid("Src -> TownDest: ForMember and ForCtorParam both configure [Town]")`.
- `AssertConfigurationIsValid_reports_an_ignored_ForMember_beside_a_ForCtorParam`: the same with `Ignore`. The same line.
- `AssertConfigurationIsValid_reports_a_record_parameter_with_no_value`: `record NeedsZip(string? City, int Zip)`. Exactly `Invalid("Src -> NeedsZip: constructor parameters with no value [Zip]")`.
- `AssertConfigurationIsValid_reports_a_nullable_parameter_with_no_value`: `record NeedsNote(string? City, string? Note)`. The line ends `[Note]`.
- `AssertConfigurationIsValid_names_the_parameter_as_declared` (Review Focus 3): `ZipDest(string? city, int zip)` with get-only `City` and `Zip`. The line ends `[zip]`.
- `A_Condition_alone_gives_a_parameter_no_value`: `NeedsZip` with `ForMember(d => d.Zip, o => o.Condition(s => true))`. The line ends `[Zip]`.
- `A_parameter_with_<case>_is_valid`, one `[Fact]` per case, each on `NeedsZip` unless named: `a_declared_default`, on `(string? city, int zip = 1)`; `a_ForCtorParam`; `a_ForMember_MapFrom`; `an_ignored_ForMember`; `a_source_member`, from a source with `Zip`. Valid.
- `A_parameter_whose_member_a_ForPath_fills_is_valid` (Review Focus 2): `record ShippedDest(ShippingDto? Shipping)`, `ShippingDto { string? City { get; set; } }`, `ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City))`. Valid, and `Map` gives `Shipping.City == "Oslo"`.
- `A_map_that_uses_no_parameterised_constructor_is_not_checked_for_parameters`: one configuration with `ConstructUsing` on `NeedsZip`, and a class with a parameterless constructor beside `(int zip)` and a get-only `Zip`. Valid.

- [ ] **Step 2: Run them to see them fail**

Filter `CtorParamValidationTests`. Expected: the six reporting tests fail, because nothing is thrown. The seven valid tests pass.

- [ ] **Step 3: Implement**

- **CP-03:** the `configuration.Members` names, in declaration order, that match both a parameter of `map.Constructor` and a key of `configuration.CtorParams`.
- **CP-04:** the parameters of `map.Constructor`, in order, that have no declared default and none of these: a `ForCtorParam`, a `ForMember` with `MapFrom` or `Ignore`, a source member of the same name, or a `ForPath` root of the same name. `Compile` computes the path roots before this.
- **`AssertConfigurationIsValid`:** add the two kinds after the existing three, with the lines above. Its summary names both.
- **`ForMember`'s remarks:** a `ForMember` beside a `ForCtorParam` for the same member is reported. **`ForCtorParam`'s summary:** a parameter that gets no value is reported, and its fixes are a source member, `ForCtorParam`, `Ignore` or a declared default.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`. When an existing profile in either test project is now reported, fix the profile only if it was wrong. A test that relied on the silent default is a finding for the log.

- [ ] **Step 5: Commit**

Stage the five files by path, then commit `#52 report a ForMember beside a ForCtorParam and a parameter with no value`.

### Task 4: Mapping onto an existing object writes the constructor's members (CP-14)

**Files:**
- Modify: `src/Maviray.Mapper/Internal/TypeMap.cs`, `src/Maviray.Mapper/Internal/TypeMapFactory.cs`
- Modify: `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`ApplyMap`)
- Modify: `src/Maviray.Mapper/IObjectMapper.cs` (the two `Map(source, destination)` overloads' remarks)
- Test: `tests/Maviray.Mapper.Tests/ExistingDestinationTests.cs`

**Interfaces:**
- Consumes: Task 2's `ResolveConstructorArgument`.
- Produces: `public IReadOnlyList<PropertyMap> ConstructorMemberMaps { get; set; } = Array.Empty<PropertyMap>();` on `TypeMap`.

- [ ] **Step 1: Write the failing tests**

In `ExistingDestinationTests`, with `TownSrc { string? Town = "fromTown"; string? City = "fromCity" }` and `TownEntity(string? town)` with a settable `Town`, each mapping onto `new TownEntity("old")`:
- `Map_onto_an_existing_object_writes_a_member_its_constructor_would_set`. `Town` is `"fromTown"`.
- `…_writes_the_ForCtorParam_value`: `ForCtorParam("town", o => o.MapFrom(s => s.City))`. `"fromCity"`.
- `…_writes_the_ForMember_MapFrom_value`: `ForMember(d => d.Town, o => o.MapFrom(s => s.City))`. `"fromCity"`.
- `…_converts_the_value_to_the_member_type`: `CountEntity(long count)` with a settable `long Count`, from `int Count = 5`. `Count` is `5L`.
- `…_writes_the_members_of_a_record` (Review Focus 4): `record TownRecord(string? Town)` onto `new TownRecord("old")`. `"fromTown"`.
- `…_keeps_an_ignored_Id`: `IdEntity(int id)` with a settable `Id`, onto an `IdEntity(7)`, with `Ignore` on `Id`. `Id` is `7`.
- `…_keeps_a_member_whose_Condition_is_false`. `"old"`.
- `…_keeps_a_member_whose_parameter_gets_no_value`: from a source without `Town`. `"old"`.
- `…_keeps_a_get_only_member`: `GetOnlyTownEntity(string? town)` with a get-only `Town`. `"old"`, and nothing throws.
- `Map_to_a_new_object_sets_a_constructor_member_only_through_the_constructor` (Review Focus 5): `CountingEntity(string? town)`, whose constructor stores `town` in a field and whose `Town` setter counts its calls. The count is `0`.

- [ ] **Step 2: Run them to see them fail**

Filter `ExistingDestinationTests`. Expected: the five tests that expect a written value fail, with `Town` still `"old"`. The five others pass.

- [ ] **Step 3: Implement**

- **`TypeMapFactory`:** for each parameter of `map.Constructor`, take the destination property of the same name, ignoring case, that `CanWrite`. When `ResolveConstructorArgument` gives it a resolver, add `new PropertyMap(property, resolver, condition)` to `ConstructorMemberMaps`. A declared default isn't a value here, so such a member is left as it is.
- **`ApplyMap`:** when `destination` isn't `null`, apply `ConstructorMemberMaps` before `PropertyMaps`, in the same loop. Move that loop into one method that both lists go through.
- **`IObjectMapper`:** the remarks say that the members the constructor would set are written through their setters, and that a member that must keep its value, such as an `Id`, needs `Ignore`.

- [ ] **Step 4: Run the test command**

Expected: all tests pass, `0 Warning(s)`. `AllocationTests` still pass.

- [ ] **Step 5: Commit**

Stage the five files by path, then commit `#52 write the constructor's members when mapping onto an existing object`.

### Task 5: The skill (CP-12), the log and the index

**Files:**
- Modify: `plugins/maviray-mapper/skills/maviray-mapper/references/behaviour.md`, `references/api.md`, `SKILL.md`
- Create: `docs/releases/0.6.0/execution-logs/2026-12-15-issue-52-constructor-members.md`
- Modify: `docs/releases/0.6.0/README.md`
- Test bed: `$TB`, the folder `skill-testbed` in the session's scratchpad, never inside the repository

**Interfaces:**
- Consumes: the messages and behaviour of Tasks 1 to 4.

- [ ] **Step 1: Write the samples first**

Pack both packages from this branch into `$TB/feed` as `0.6.0-local.1`, point the samples at that version, and bump the version on every repack. In `$TB/samples`, beside the 0.5.0 checks:
- checks that each new skill statement holds: `Ignore` and a false `Condition` pass the default; the CP-03 and CP-04 lines; CP-05's exception; mapping onto an existing object writes a constructor member and keeps an ignored one;
- every new C# block the skill will show, compiled and run.

Run: `dotnet run -c Release` in `$TB/samples`. Expected: `all samples passed`.

- [ ] **Step 2: Update the skill**

- **`behaviour.md`:**
  - "Records and constructors" says what `Ignore` and `Condition` do on a member the constructor sets, that `ForCtorParam` needs `MapFrom` and wins over a `ForMember` for the same member, which is reported, and which parameters are reported as having no value, with the fixes;
  - "Mapping onto an existing object" says that the members the constructor would set are written through their setters, and that `Ignore` keeps one;
  - the error table quotes the CP-03 and CP-04 lines and CP-05's exception.
- **`api.md`:** the `ForCtorParam` row says it needs `MapFrom`. The `AssertConfigurationIsValid` row names the two new kinds.
- **`SKILL.md`:** common-mistakes rows for a `ForMember` beside a `ForCtorParam` for the same member, and for a record parameter with no source member.

- [ ] **Step 3: Check the skill**

- **Samples:** `python check_skill_samples.py <skill folder> $TB/samples`. Expected: no block missing.
- **Description:** still starts "Use when" and stays under 1,024 characters.
- **Manifest:** `claude plugin validate plugins/maviray-mapper` passes.

- [ ] **Step 4: Write the log and the index row**

The log records each task's commits and test results, the rulings, the final review, and anything Task 3's Step 4 found. The index row for #52 becomes "In review", with links to this plan and the log, and the Layout lists `execution-logs/`.

- [ ] **Step 5: Commit**

Stage the skill files, the log and the index by path, then commit `#52 keep the skill in step with the constructor checks`.
