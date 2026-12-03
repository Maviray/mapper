# Issue 6: Test every documented feature. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** every feature the README lists has a passing test, and the five defects found in the review of #5 are fixed, each behind a test that failed first.

**Architecture:** New test classes, one per feature area, beside the ones from #5, which stay untouched. Tests of behaviour the engine already has (*pins*) pass on their first run. Each defect fix (*fix*) starts with a test that fails for the stated reason, then the smallest engine change that makes it pass, in its own commit.

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Mapper engine design](../specs/2026-12-02-mapper-engine-design.md), decisions MP-03 step 2, MP-06, MP-07 and MP-13.

**Before you start:** PR #9 (issue #5) is merged. Cut `feature/6-test-documented-features` from `develop`. The spec amendment (MP-13, and the MP-09 line on member access) is committed in Task 7.

## Global Constraints

- Behaviour is unchanged except for the five MP-13 fixes. **A pin that fails stops the work:** report it to the maintainer (MP-07), and don't change the test or the engine.
- MP-13's behaviour, verbatim, is what the fixes deliver:
  1. A lambda inside a selector guards its own chains; a null link gives the default of that lambda's result type, for that call only.
  2. Each branch of a conditional, each operand of `??`, and the right operand of `&&` and `||` guard their own chains; a null link gives the default of that operand's type. A chain anywhere else still makes the whole selector `null`.
  3. A destination passed to `Map` that implements `ICollection<T>` of the destination element type, isn't an array and isn't read-only is cleared, filled and returned; any other destination gets a new collection.
  4. `ForMember(d => d.Inner.Name, …)` throws `ArgumentException` naming `ForPath`.
  5. `FromAssemblies` skips open generic profile types.
- **Tests:** namespace `Maviray.Mapper.Tests`, one public test class per file, fixture types nested and private, AwesomeAssertions, sentence names with underscores (MP-06). The test files from #5 aren't edited.
- **Every profile in the test assembly constructs without throwing.** `FromAssemblies` tests scan this assembly and create every concrete profile with a public parameterless constructor. A profile whose configuration is meant to throw configures in a method, not in its constructor.
- The test project's nullable rules apply: a selector over a nullable member uses `!` (`s => s.Address!.City`).
- Commits are signed, staged by path, with subjects starting `#6`. Each fix is its own commit.

## Review Focus

1. **A scoped guard that changes a result outside its scope.** Expected: `s => s.Address!.City` with a null `Address` still gives `null` for the whole selector after the rewriter change. Pinned by Task 2, `MapFrom_yields_null_when_a_link_in_the_chain_is_null`, which runs before and after both fixes.
2. **A lambda whose result is a value type.** Expected: the default (`0`), not an exception or a boxed `null`. Pinned by Task 2, `MapFrom_gives_the_default_for_a_value_type_inside_a_nested_lambda`.
3. **Filling a collection that can't be filled.** Expected: an array or a read-only destination gets a new collection, and the one passed in is left as it was. Pinned by Task 5, `Map_onto_an_existing_array_returns_a_new_array` and `Map_onto_a_read_only_collection_returns_a_new_list`.
4. **`ForMember` with a value-type member,** whose expression the compiler wraps in a conversion. Expected: still accepted after the bug 4 fix. Pinned by Task 3, `ForMember_accepts_a_value_type_member`.
5. **Culture-sensitive text.** Expected: numbers become text in the invariant culture under any current culture. Pinned by Task 6, `Converts_values_to_text_in_the_invariant_culture`, run under `de-DE`.

---

### Task 1: Profile discovery, and fix 5

**Files:** Create `tests/Maviray.Mapper.Tests/ProfileDiscoveryTests.cs`. Modify `src/Maviray.Mapper/MappingConfiguration.cs` (`IsProfileType`).

**Interfaces:** Produces `private static bool IsProfileType(Type type)`, which also returns `false` when `type.ContainsGenericParameters`.

- [ ] **Step 1: Write the pins.** Fixtures: `DiscoverySource { string Name }`, `DiscoveryTarget { string Label }`, `Skipped { string Label }`, `SkippedTarget { string Label }`; `DiscoveredProfile` maps `DiscoverySource → DiscoveryTarget` with `ForMember(d => d.Label, o => o.MapFrom(s => "discovered:" + s.Name))`; an `abstract` profile (protected constructor) and a `ParameterizedProfile(string label)` both map `Skipped → SkippedTarget` with `Label` from a constant (`"abstract"`, `label`).
  - `FromAssemblies_builds_maps_from_the_profiles_it_finds`: `FromAssemblies(typeof(ProfileDiscoveryTests).Assembly)`, then `Map<DiscoveryTarget>(new DiscoverySource { Name = "x" }).Label` is `"discovered:x"`.
  - `FromAssemblies_skips_profiles_it_cannot_create`: the same configuration maps `new Skipped { Label = "own" }` to `Label == "own"`, by convention.
  - `FromProfileCollection_builds_maps_from_the_given_profiles`: `FromProfileCollection([new DiscoveredProfile()])` gives `"discovered:x"`.
- [ ] **Step 2: Run them.** `dotnet test -c Release`. Expected: PASS, 22 tests.
- [ ] **Step 3: Commit.** `#6 pin profile discovery`
- [ ] **Step 4: Write the failing test for fix 5.** Add the nested `private sealed class OpenGenericProfile<T> : MappingProfile { }` and `FromAssemblies_skips_open_generic_profiles`: `FromAssemblies(typeof(ProfileDiscoveryTests).Assembly)` doesn't throw.
- [ ] **Step 5: Run it.** Expected: FAIL. The new test and the two `FromAssemblies` pins throw `ArgumentException` ("…ContainsGenericParameters is true").
- [ ] **Step 6: Fix.** `IsProfileType` adds `&& !type.ContainsGenericParameters`.
- [ ] **Step 7: Run all tests.** Expected: PASS, 23.
- [ ] **Step 8: Commit.** `#6 skip open generic profiles in FromAssemblies`

### Task 2: Null-safe selectors, and fixes 1 and 2

**Files:** Create `tests/Maviray.Mapper.Tests/NullSafeSelectorTests.cs`. Modify `src/Maviray.Mapper/Internal/NullSafeExpressionRewriter.cs`.

**Interfaces:** `Rewrite<TSource, TSourceMember>` keeps its signature. `Visitor` gains the scopes below.

Fixtures: `Customer { Address? Address; bool HasAddress; List<Line> Lines }`, `Address { string City }`, `Line { Product? Product }`, `Product { string Name; decimal Price }`, `CustomerDto { string? City; List<string?> ProductNames; decimal Total; bool OutsideBerlin }`. One nested profile per selector, each mapping `Customer → CustomerDto` with one `ForMember`.

- [ ] **Step 1: Write the pin.** `MapFrom_yields_null_when_a_link_in_the_chain_is_null`: `MapFrom(s => s.Address!.City)`. With `Address = null`, `City` is `null`; with `City = "Berlin"`, it is `"Berlin"`.
- [ ] **Step 2: Run it.** Expected: PASS.
- [ ] **Step 3: Write the failing tests for fix 1.**
  - `MapFrom_guards_a_chain_inside_a_nested_lambda`: `MapFrom(s => s.Lines.Select(l => l.Product!.Name).ToList())`, with lines whose products are `{ Name = "a" }` and `null`, gives `ProductNames` equal to `"a", null`.
  - `MapFrom_gives_the_default_for_a_value_type_inside_a_nested_lambda`: `MapFrom(s => s.Lines.Sum(l => l.Product!.Price))`, with products priced `2.5m` and `null`, gives `Total == 2.5m`.
- [ ] **Step 4: Run them.** Expected: FAIL with `InvalidOperationException`, "variable 'l' of type … referenced from scope '', but it is not defined". `MapFrom` compiles its selector when the profile is constructed, so while these two fail, the `FromAssemblies` pins of Task 1 fail as well. They pass again at step 6.
- [ ] **Step 5: Fix: scoped guards for lambdas.** Move the loop in `Rewrite` that wraps guards into a helper, `private static Expression Guard(Expression body, IReadOnlyList<(ParameterExpression Local, Expression Value)> guards, Expression whenNull)`. The root uses it with the boxed body and `Constant(null, typeof(object))`. In `Visitor`, the guard list becomes the current scope's, and `Expression VisitScoped(Expression node)` visits `node` with a fresh list, then returns `Guard(visited, thatList, Expression.Default(visited.Type))`. Override `VisitLambda<T>` to `node.Update(VisitScoped(node.Body), node.Parameters)`.
- [ ] **Step 6: Run all tests.** Expected: PASS, the pin included.
- [ ] **Step 7: Commit.** `#6 guard chains inside a nested MapFrom lambda on their own`
- [ ] **Step 8: Write the failing tests for fix 2.**
  - `MapFrom_keeps_a_conditional_fallback`: `MapFrom(s => s.Address == null ? "n/a" : s.Address.City)`. With `Address = null` it gives `"n/a"`; with `City = "Berlin"` it gives `"Berlin"`.
  - `MapFrom_keeps_a_coalesce_fallback`: `MapFrom(s => s.Address!.City ?? "n/a")`. With `Address = null` it gives `"n/a"`.
  - `MapFrom_guards_the_right_operand_of_a_logical_and`: `MapFrom(s => !(s.HasAddress && s.Address!.City == "Berlin"))`. With `HasAddress = true` and `Address = null` it gives `OutsideBerlin == true`.
- [ ] **Step 9: Run them.** Expected: FAIL. The first two give `null`, and the third gives `false`.
- [ ] **Step 10: Fix: scoped guards for fallbacks.** Override `VisitConditional` to `node.Update(Visit(node.Test), VisitScoped(node.IfTrue), VisitScoped(node.IfFalse))`. Override `VisitBinary` so that `Coalesce` scopes both operands, `AndAlso` and `OrElse` scope the right operand, and every other node type goes to `base.VisitBinary`. Use `node.Update` and keep `node.Conversion`.
- [ ] **Step 11: Run all tests.** Expected: PASS.
- [ ] **Step 12: Commit.** `#6 keep explicit fallbacks in MapFrom selectors`

### Task 3: Configuration options, and fix 4

**Files:** Create `PathOptionTests.cs`, `ConvertUsingTests.cs`, `CtorParamValidationTests.cs` and `MemberSelectionTests.cs` in `tests/Maviray.Mapper.Tests/`. Modify `src/Maviray.Mapper/Internal/ReflectionHelper.cs` (`GetMemberName`).

**Interfaces:** `GetMemberName(LambdaExpression)` keeps its signature. It throws `ArgumentException` when the member's receiver isn't the lambda's parameter.

- [ ] **Step 1: Write the pins.**
  - `ForPath_Ignore_leaves_the_path_unset`: `ForPath(d => d.Nested.Leaf, o => o.Ignore())`, where `Dest.Nested` is `Nested?` and starts `null`, leaves `Nested` `null`.
  - `ForPath_Condition_maps_only_when_true`: `ForPath(d => d.Nested.Leaf, o => { o.Condition(s => s.Enabled); o.MapFrom(s => s.Value); })`. With `Enabled = true` and `Value = "v"`, `Nested.Leaf` is `"v"`; with `Enabled = false`, `Nested` is `null`.
  - `ConvertUsing_replaces_member_by_member_mapping`: `CreateMap<Pair, PairSum>().ConvertUsing(s => new PairSum { Total = s.A + s.B })` gives `Total == 5` for `A = 2, B = 3`.
  - `ConvertUsing_applies_to_a_nested_member`: with `CreateMap<Money, string>().ConvertUsing(m => m.Amount + " " + m.Currency)` and `CreateMap<Order, OrderDto>()`, an order priced `{ Amount = 10, Currency = "EUR" }` gives `Price == "10 EUR"`.
  - `AssertConfigurationIsValid_exempts_a_ConvertUsing_pair`: a `ConvertUsing` pair whose destination has a member with no source doesn't throw.
  - `AssertConfigurationIsValid_reports_a_ForCtorParam_that_names_no_parameter`: `CreateMap<Src, Rec>().ForCtorParam("missing", o => o.MapFrom(s => s.X))` throws `InvalidOperationException` with a message matching `*missing*`.
  - `ForMember_accepts_a_value_type_member`: `ForMember<object>(d => d.Count, o => o.MapFrom(s => 3))` maps `Count == 3`. The explicit `object` makes the compiler box `d.Count` in a conversion, which `GetMemberName` unwraps.
- [ ] **Step 2: Run them.** Expected: PASS.
- [ ] **Step 3: Commit.** `#6 pin ForPath options, ConvertUsing and constructor-parameter validation`
- [ ] **Step 4: Write the failing test for fix 4.** `ForMember_rejects_a_nested_destination_member`: a nested `NestedMemberProfile`, with an empty constructor and a `Configure()` method that calls `CreateMap<Outer, OuterDto>().ForMember(d => d.Inner.Name, o => o.MapFrom(s => "nested"))`. `new NestedMemberProfile().Configure()` throws `ArgumentException` with a message matching `*ForPath*`.
- [ ] **Step 5: Run it.** Expected: FAIL, because nothing is thrown.
- [ ] **Step 6: Fix.** In `GetMemberName`, after unwrapping the `UnaryExpression`, accept the `MemberExpression` only when its `Expression` is the lambda's parameter. Otherwise throw `ArgumentException`: `Expression '{expression}' must select a member of the destination itself (e.g. x => x.Property). Use ForPath for a nested member such as x => x.Inner.Property.`, with `nameof(expression)`.
- [ ] **Step 7: Run all tests.** Expected: PASS.
- [ ] **Step 8: Commit.** `#6 reject a nested member in ForMember`

### Task 4: Context flow

**Files:** Create `tests/Maviray.Mapper.Tests/ContextFlowTests.cs`.

- [ ] **Step 1: Write the pins.** Every call passes `opts => opts.Items["scope"] = "s1"`, and every resolver reads `(string)ctx.Items["scope"]`.
  - `Items_reach_a_resolver_on_a_nested_object`: `Outer { Inner Inner }`, where the `Inner → InnerDto` map's `Scoped` comes from the context. `dto.Inner.Scoped` is `"s1"`.
  - `Items_reach_a_resolver_on_each_collection_element`: `Outer { List<Inner> Children }`. Every child's `Scoped` is `"s1"`.
  - `ForCtorParam_MapFrom_with_context_reads_Items`: the record `ScopedRecord(string Scoped)`, with `ForCtorParam("Scoped", o => o.MapFrom((s, ctx) => (string)ctx.Items["scope"]))`. `Scoped` is `"s1"`.
  - `ForPath_MapFrom_with_context_reads_Items`: `ForPath(d => d.Nested.Leaf, o => o.MapFrom((s, ctx) => (string)ctx.Items["scope"]))`. `Nested.Leaf` is `"s1"`.
- [ ] **Step 2: Run them.** Expected: PASS.
- [ ] **Step 3: Commit.** `#6 pin context values across the object graph`

### Task 5: Destinations and sources, and fix 3

**Files:** Create `ArrayMappingTests.cs`, `ExistingDestinationTests.cs`, `NonGenericMapTests.cs`, `NullSourceTests.cs` and `BaseTypeMapTests.cs` in `tests/Maviray.Mapper.Tests/`. Modify `src/Maviray.Mapper/Internal/CollectionMapper.cs` and `src/Maviray.Mapper/Internal/ObjectMapper.cs`.

**Interfaces:** `CollectionMapper.Map(ObjectMapper mapper, object source, Type destinationType, object destination, ResolutionContext context)`. `ObjectMapper.MapCore` passes its `destination`.

Fixtures, where used: `Item { int Id; string Name }` and `ItemDto { int Id; string Name; string Extra }`, with `CreateMap<Item, ItemDto>()`.

- [ ] **Step 1: Write the pins.**
  - `Maps_a_list_to_an_array`: `Map<ItemDto[]>(new List<Item> { 1, 2 })` gives ids `1, 2`.
  - `Maps_an_array_to_a_list`: `Map<List<ItemDto>>(new[] { item1, item2 })` gives ids `1, 2`.
  - `Map_onto_an_existing_object_overwrites_its_members_and_returns_it`: mapping `{ Id = 2, Name = "new" }` onto `{ Id = 1, Name = "old", Extra = "keep" }` returns the same instance, with `Id == 2`, `Name == "new"` and `Extra == "keep"`.
  - `Map_of_a_null_source_onto_an_existing_object_returns_it_unchanged`: `Map<Item, ItemDto>(null, existing)` returns `existing`, unchanged.
  - `Map_onto_an_existing_array_returns_a_new_array`: mapping two items onto an `ItemDto[1]` returns a different array of length 2, and the original is unchanged.
  - `Map_onto_a_read_only_collection_returns_a_new_list`: mapping onto `new ReadOnlyCollection<ItemDto>([...])`, with the declared destination `IList<ItemDto>`, returns a different instance with the mapped ids.
  - `Non_generic_Map_maps_between_runtime_types`: `Map(item, typeof(Item), typeof(ItemDto))` is an `ItemDto` with the item's values.
  - `Map_of_a_null_source_gives_null_or_the_default`: `Map<ItemDto>(null)` is `null`, `Map<Item, ItemDto>(null)` is `null`, and `Map<int>(null)` is `0`.
  - `A_map_for_a_base_class_is_used_for_a_derived_type`: `CreateMap<Animal, AnimalDto>().ForMember(d => d.Kind, o => o.MapFrom(_ => "from-base"))`, and `Map<AnimalDto>(new Dog())` gives `Kind == "from-base"`.
  - `A_map_for_an_interface_is_used_for_an_implementation`: `CreateMap<INamed, NamedDto>().ForMember(d => d.Label, o => o.MapFrom(s => "named:" + s.Name))`, and `Map<NamedDto>(new Person { Name = "x" })` gives `"named:x"`.
- [ ] **Step 2: Run them.** Expected: PASS.
- [ ] **Step 3: Commit.** `#6 pin destinations, sources and map resolution`
- [ ] **Step 4: Write the failing test for fix 3.** `Map_onto_an_existing_list_fills_it`: `Map(new List<Item> { 1, 2 }, existing)`, where `existing` is `new List<ItemDto> { new() { Id = 99 } }`, returns `existing`, whose ids are now `1, 2`.
- [ ] **Step 5: Run it.** Expected: FAIL, because a different instance is returned.
- [ ] **Step 6: Fix.** `CollectionMapper.Map` takes `destination`. After mapping the elements, when `destination` isn't `null`, isn't an array, implements `ICollection<>` of the element type, and that interface's `IsReadOnly` is `false`: call `Clear`, `Add` each mapped element, and return `destination`. Call those through the closed `ICollection<T>` interface by reflection. Otherwise keep today's path. `MapCore` passes `destination`.
- [ ] **Step 7: Run all tests.** Expected: PASS, the array and read-only pins included.
- [ ] **Step 8: Commit.** `#6 fill an existing collection passed to Map`

### Task 6: Scalar conversions and the nesting limit

**Files:** Create `tests/Maviray.Mapper.Tests/ScalarConversionTests.cs` and `tests/Maviray.Mapper.Tests/NestingLimitTests.cs`.

- [ ] **Step 1: Write the pins.** Each test maps a source to a destination whose same-named members differ in type, through `CreateMap<,>()`.
  - `Converts_nullable_values`: `int? 5` becomes `int 5`, and `int 7` becomes `int? 7`.
  - `Converts_numbers_and_text_to_enums`: `2` and `"shipped"` both become `Status.Shipped`, given `enum Status { Open = 1, Shipped = 2 }`.
  - `Converts_text_to_a_Guid`: a fixed GUID's text becomes that `Guid`.
  - `Converts_values_to_text_in_the_invariant_culture`: under `CultureInfo.CurrentCulture = new CultureInfo("de-DE")`, restored in `finally`: `1.5m` becomes `"1.5"`, `Status.Shipped` becomes `"Shipped"`, and a `Guid` becomes its `ToString()`.
  - `Converts_between_IConvertible_types`: `"42"` becomes `int 42`, and `int 7` becomes `long 7`.
  - `A_graph_nested_10_levels_deep_maps`: a chain of 10 `Node { Node? Child }` objects maps to 10 `NodeDto` objects.
  - `A_graph_nested_11_levels_deep_throws_MappingRecursionException`: a chain of 11 throws `MappingRecursionException` with `MaxDepth == 10`.

  The limit is checked on entry to each object as `Depth >= 10`, before the depth is raised, so 10 objects map and the 11th throws. If the engine shows a different boundary, the test pins what it does, and the log says so. The README states the limit (MP-09).
- [ ] **Step 2: Run them.** Expected: PASS. All tests: 59.
- [ ] **Step 3: Commit.** `#6 pin scalar conversions and the nesting limit`

### Task 7: Record the work and open the pull request

**Files:** Modify `docs/releases/0.1.0/specs/2026-12-02-mapper-engine-design.md` (MP-13, and the MP-09 line, already drafted) and `docs/releases/0.1.0/README.md` (the #6 row). Create this plan and `docs/releases/0.1.0/execution-logs/2026-12-02-issue-6-test-documented-features.md`.

- [ ] **Step 1: Check coverage.** For each bullet in the README's *What it covers*, name its test or tests in the log.
- [ ] **Step 2: Write the log, and the #6 row** (`In review, <date>`, with plan and log links).
- [ ] **Step 3: Commit.** `#6 record the plan, the log and the MP-13 amendment`
- [ ] **Step 4: Run the final whole-branch review,** then push and open the pull request `#6 test every documented feature, and fix five engine defects` into `develop`, listing the five fixes and `Refs #6`. Expected: *Build and test* passes. #6 is closed by hand after the merge.
