# Issue 17: Nullable maps and exceptions. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** fix two defects:
- an empty `CreateMap<S, T?>()` maps as `T` instead of giving default members;
- an exception thrown by the user's own code reaches the caller as thrown, not wrapped in `TargetInvocationException`.

It also documents filling an existing collection, and adds tests for documented behaviour that has none.

**Architecture:**
- **FU-01:** `MappingConfiguration` leaves out, while compiling, a map whose destination is `T?` (a struct that isn't a collection) and which configures nothing. That map never enters the registry, so `MapCore`'s MP-15 redirect maps the pair as `T`.
- **FU-02:** one internal class, `UnwrappedReflection`, makes every reflection call the engine makes. Each call passes `BindingFlags.DoNotWrapExceptions`.
- **FU-03 and FU-04** change no code, only docs and tests.

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Nullable maps and exceptions](../specs/2026-12-03-nullable-map-and-exceptions-design.md), decisions FU-01 to FU-04. FU-05 is done (5f5bae1).

**Before you start:**
- **Branch:** `feature/17-nullable-map-and-exceptions`, at 5f5bae1, which holds the spec, the release index and FU-05.
- **Suite:** 88 tests, with 0 warnings.
- **This plan:** it is in the working tree, and Task 5 commits it.

## Global Constraints

- **Behaviour changes only as FU-01 and FU-02 state.** FU-03 and FU-04 change no behaviour.
- **The build rules stay as they are:**
  - analyzers at `10.0-recommended`, with warnings as errors;
  - nullable enabled, and XML docs on the public API;
  - no package dependency, and no new public type.
- **Tests follow the #6 conventions:**
  - namespace `Maviray.Mapper.Tests`, one public class per file;
  - private nested fixtures, AwesomeAssertions, and sentence names.
- **Every profile in the test assembly constructs without throwing.** `FromAssemblies` creates them all. The FU-02 tripwire profile throws only when a test arms it.
- **Commits** are signed, staged by path, and start `#17`. Nothing private is named (MP-08).
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **An empty `T?` map declared for an interface of the source,** `CreateMap<IPointSource, PointDto?>()`. Expected: it maps as `T`, through the interface's map for `T`. Pinned by Task 1.
2. **A `T?` map configured only with `ForCtorParam("value", …)`.** Expected: it still comes first, because it configures something. Pinned by Task 1.
3. **A user exception two levels down the graph.** Expected: it arrives as thrown, not wrapped once per level. Pinned by Task 2.
4. **A struct parameter that falls back to its default,** where the struct has a parameterless constructor that throws (C# 10). Expected: the struct's exception, as thrown. Pinned by Task 2.
5. **An element that fails to map while an existing list is filled.** Expected: the list is unchanged, and the element's exception arrives as thrown. Pinned by Task 3.

---

### Task 1: An empty map for a nullable struct maps as the struct (FU-01)

**Files:**
- Modify `src/Maviray.Mapper/Internal/TypeMapConfiguration.cs`, `src/Maviray.Mapper/MappingConfiguration.cs` (the `IEnumerable<MappingProfile>` constructor) and `src/Maviray.Mapper/MappingProfile.cs` (the `CreateMap` doc).
- Test: `tests/Maviray.Mapper.Tests/NullableStructDestinationTests.cs`.

**Interfaces:** `TypeMapConfiguration.ConfiguresNothing` (`bool`, internal). Nothing public changes.

- [ ] **Step 1: Write the tests.** Reuse `Point`, `PointDto`, `Shape`, `ShapeDto` and the `Mapper(profile)` helper.

  **New fixtures:**
  - `IPointSource { int X { get; } }`, and `PointSource : IPointSource`.
  - **`EmptyNullablePairProfile`:**
    - `CreateMap<Point, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "p" + s.X))`;
    - `CreateMap<Point, PointDto?>()`;
    - `CreateMap<Shape, ShapeDto>()`.
  - **`EmptyNullableInterfaceProfile`:**
    - `CreateMap<IPointSource, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "i" + s.X))`;
    - `CreateMap<IPointSource, PointDto?>()`.
  - **`CtorParamNullablePairProfile`:**
    - `CreateMap<Point, PointDto>()`, with the same `Label` member;
    - `CreateMap<Point, PointDto?>().ForCtorParam("value", p => p.MapFrom(s => new PointDto { X = -2 }))`.

  ```csharp
  // Fail before the fix: each gives PointDto { X = 0, Label = null }.
  Mapper(new EmptyNullablePairProfile()).Map<PointDto?>(new Point { X = 3 })
      .Should().Be(new PointDto { X = 3, Label = "p3" });            // An_empty_map_for_a_nullable_struct_maps_as_the_struct
  Mapper(new EmptyNullablePairProfile()).Map<ShapeDto>(new Shape { P = new Point { X = 3 } }).P
      .Should().Be(new PointDto { X = 3, Label = "p3" });            // An_empty_map_for_a_nullable_struct_member_maps_as_the_struct
  Mapper(new EmptyNullableInterfaceProfile()).Map<PointDto?>(new PointSource { X = 3 })
      .Should().Be(new PointDto { X = 3, Label = "i3" });            // An_empty_map_for_a_nullable_struct_declared_for_an_interface_maps_as_the_struct

  // Pin, which passes before and after. The existing A_map_registered_for_the_nullable_struct_itself_comes_first
  // pins ConvertUsing.
  Mapper(new CtorParamNullablePairProfile()).Map<PointDto?>(new Point { X = 3 })
      .Should().Be(new PointDto { X = -2 });                         // A_nullable_struct_map_configured_only_with_ForCtorParam_still_comes_first
  ```
- [ ] **Step 2: Run.** Expected: total 92, failed 3. The three failures are the first three tests above.
- [ ] **Step 3: Implement.**
  - `TypeMapConfiguration.ConfiguresNothing` is true when all of these hold:
    - `Members`, `CtorParams` and `Paths` are empty;
    - `CustomConverter` and `CustomConstructor` are `null`.
  - The `MappingConfiguration(IEnumerable<MappingProfile>)` constructor filters before `.Select(TypeMapFactory.Compile)`. It drops each configuration for which all of these hold:
    - `ConfiguresNothing`;
    - `Nullable.GetUnderlyingType(DestinationType)` is a type;
    - `!CollectionMapper.IsCollection` of that type.

    Give the filter a one-line comment that names FU-01.
  - Add `<remarks>` to `MappingProfile.CreateMap`: "A map to a nullable struct, such as `CreateMap<Point, PointDto?>()`, that configures nothing has no effect: the source maps to `PointDto?` as it maps to `PointDto`. Configure it, for example with `ConvertUsing`, to map the nullable struct its own way." In XML, write the generics with `&lt;` and `&gt;` inside `<c>`.
  - **Why it's done while compiling:** the spec leaves the place open. Done here, the map never enters the registry, so `TryResolveMap`'s walk over base types and interfaces can't find it either (Review Focus 1), and `MapCore` gets no new branch.
- [ ] **Step 4: Run all.** Expected: `0 Warning(s)`, and PASS, 92.
- [ ] **Step 5: Commit.** `#17 map an empty map for a nullable struct as the struct`

### Task 2: An exception from the user's code reaches the caller as thrown (FU-02)

**Files:**
- Create `src/Maviray.Mapper/Internal/UnwrappedReflection.cs`.
- Modify:
  - `src/Maviray.Mapper/Internal/ObjectMapper.cs` (`ApplyMap`, `ApplyPath`, `CreateDestination`, `DefaultValue`);
  - `src/Maviray.Mapper/Internal/CollectionMapper.cs` (`Map`, `TryFill`, `TryCreateConcreteCollection`);
  - `src/Maviray.Mapper/Internal/TypeMapFactory.cs` (`ResolveSourceValue`);
  - `src/Maviray.Mapper/MappingConfiguration.cs` (`FromAssemblies`, code and doc);
  - `src/Maviray.Mapper/IObjectMapper.cs` (the interface's `<remarks>`).
- Test: create `tests/Maviray.Mapper.Tests/UserCodeExceptionTests.cs`.

**Interfaces:**

```csharp
internal static class UnwrappedReflection
{
    public static object? GetValue(PropertyInfo property, object? target);
    public static void SetValue(PropertyInfo property, object? target, object? value);
    public static object? Invoke(MethodInfo method, object target, params object?[] arguments);
    public static object Construct(ConstructorInfo constructor, object?[] arguments);
    public static object? CreateInstance(Type type); // the public parameterless constructor, or a struct's default
}
```

- [ ] **Step 1: Write the tests.**

  **Shared pieces:**
  - **The exception:** `private sealed class UserCodeException(string thrower) : Exception(thrower)`. If an analyzer asks for the standard constructors, add them.
  - **The helper:** `ShouldThrowAsThrown(Action act, string thrower)`.
    - It asserts `act.Should().Throw<UserCodeException>()`, with message `thrower`.
    - It asserts that the first line of the exception's `StackTrace` contains `thrower`. That proves the exception is the user's own and its trace starts where it was thrown.
  - **The throwers:** each fixture below throws `new UserCodeException("<its type name>")`. The test passes that type name as `thrower`.
  - **The data:** sources are `AmountSource { int Amount }` or `new List<int> { 1 }`, unless the table says otherwise.

  Each test is named `<prefix>_throws_to_the_caller_as_thrown`:

  | Prefix | Fixture that throws | Call | Engine call site |
  | --- | --- | --- | --- |
  | `A_constructor_with_parameters` | `ValidatingRecord`: a ctor `(int amount)` that throws, and `int Amount { get; }` | `Map<ValidatingRecord>(source)` | `CreateDestination`, `Constructor.Invoke` |
  | `A_parameterless_constructor` | `ThrowingDefaultConstructor`: ctor throws, `int Amount { get; set; }` | `Map<ThrowingDefaultConstructor>(source)` | `CreateDestination`, `Activator` |
  | `A_struct_default_from_a_throwing_constructor` | `Tripwire`: a struct whose explicit parameterless ctor throws. It's the parameter of `NeedsTripwire(Tripwire tripwire)`, which the source has no member for. | `Map<NeedsTripwire>(source)` | `DefaultValue` |
  | `A_property_setter` | `ThrowingSetter`: `int Amount { get => 0; set => throw }` | `Map<ThrowingSetter>(source)` | `ApplyMap`, `SetValue` |
  | `A_source_getter_read_by_convention` | `ThrowingGetterSource`: `int Amount => throw`. It maps to `AmountTarget { int Amount }`, with no profile. | `Map<AmountTarget>(new ThrowingGetterSource())` | `ResolveSourceValue` |
  | `A_ForPath_intermediate_getter` | `GetterPathTarget`: `PathInner Inner { get => throw; set { } }` | ForPath map, below | `ApplyPath`, `GetValue` |
  | `A_ForPath_intermediate_constructor` | `ThrowingInner`: ctor throws, `string? City`. It's the type of `ConstructorPathTarget.Inner`, which starts `null`. | ForPath map | `ApplyPath`, `Activator` |
  | `A_ForPath_intermediate_setter` | `SetterPathTarget`: `PathInner? Inner { get => null; set => throw }` | ForPath map | `ApplyPath`, intermediate `SetValue` |
  | `A_ForPath_leaf_setter` | `LeafInner`: `string? City { get => null; set => throw }`. It's the type of `LeafPathTarget.Inner`, which starts `new()`. | ForPath map | `ApplyPath`, leaf `SetValue` |
  | `IsReadOnly_of_an_existing_collection` | `ThrowingIsReadOnlyList : List<int>, ICollection<int>`, with `bool ICollection<int>.IsReadOnly => throw` | `Map(source, new ThrowingIsReadOnlyList())` | `TryFill`, `GetValue` |
  | `Clear_of_an_existing_collection` | `ThrowingClearCollection : Collection<int>`, where `ClearItems` throws | `Map(source, new ThrowingClearCollection())` | `TryFill`, `Clear` |
  | `Add_to_an_existing_collection` | `ThrowingAddCollection : Collection<int>`, where `InsertItem` throws | `Map(source, new ThrowingAddCollection())` | `TryFill`, `Add` |
  | `A_collection_constructor` | `ThrowingConstructorCollection : Collection<int>`, where the ctor throws | `Map<ThrowingConstructorCollection>(source)` | `TryCreateConcreteCollection`, `Activator` |
  | `Add_to_a_new_collection` | `ThrowingAddCollection` | `Map<ThrowingAddCollection>(source)` | `TryCreateConcreteCollection`, `Add` |
  | `A_profile_constructor_in_FromAssemblies` | `TripwireProfile`. Its ctor throws only while a `private static readonly AsyncLocal<bool> Armed` is true. | Set `Armed.Value = true`, call `FromAssemblies(typeof(UserCodeExceptionTests).Assembly)`, and reset `Armed` in `finally` | `FromAssemblies`, `Activator` |
  | `An_exception_two_levels_down_the_graph` | `ThrowingDefaultConstructor`, as `OuterTarget.Middle.Inner`. The source is `OuterSource { MiddleSource Middle }`, with `MiddleSource { AmountSource Inner }`. | `Map<OuterTarget>(new OuterSource())` | Review Focus 3 |

  **The ForPath map:** `PathSource { string City = "Oslo" }`, and `PathInner { string? City { get; set; } }`, which doesn't throw. `PathProfile` maps each of the four `…PathTarget` types with `ForPath(d => d.Inner.City, o => o.MapFrom(s => s.City))`. Where `Inner` is nullable, write `d.Inner!.City`.
- [ ] **Step 2: Run.** Expected: total 108, failed 16. Every new test fails, because the engine throws `TargetInvocationException`.
- [ ] **Step 3: Implement `UnwrappedReflection`, and use it at every call site in the table.**
  - **Every method passes `BindingFlags.DoNotWrapExceptions`:**
    - `property.GetValue(target, BindingFlags.DoNotWrapExceptions, null, null, null)`;
    - `property.SetValue(target, value, BindingFlags.DoNotWrapExceptions, null, null, null)`;
    - `method.Invoke(target, BindingFlags.DoNotWrapExceptions, null, arguments, null)`;
    - `constructor.Invoke(BindingFlags.DoNotWrapExceptions, null, arguments, null)`;
    - `Activator.CreateInstance(type, BindingFlags.Public | BindingFlags.Instance | BindingFlags.CreateInstance | BindingFlags.DoNotWrapExceptions, null, null, null)`.
  - **Also convert `CollectionMapper.Map`'s `List<T>` creation,** so no direct reflection call remains.
  - **Why this way:** the spec offers `DoNotWrapExceptions` or a rethrow through `ExceptionDispatchInfo`. This plan picks the flag: the exception is never wrapped, so there is no catch to get wrong, and the stack trace is untouched.
  - **Docs:**
    - `IObjectMapper` gets `<remarks>`: "An exception thrown by your own code while an object is mapped reaches the caller as it was thrown. That code is a constructor, a property getter or setter, a collection's `Add` or `Clear`, or a delegate such as a `MapFrom` resolver. The mapper's own failures are a `MappingRecursionException`, and an `InvalidOperationException` for a pair it can't map."
    - `FromAssemblies`'s summary gains: "An exception thrown by a profile's constructor reaches the caller as it was thrown."
- [ ] **Step 4: Check that no reflection call is left outside the helper.**

  Run: `grep -rnE "\.(GetValue|SetValue)\(|\.Invoke\(|Activator\.CreateInstance" src/Maviray.Mapper --include=*.cs | grep -v UnwrappedReflection.cs`

  Expected: one line, `configureOptions?.Invoke(options)` in `ObjectMapper.cs`, which is a delegate call.
- [ ] **Step 5: Run all.** Expected: `0 Warning(s)`, and PASS, 108.
- [ ] **Step 6: Commit.** `#17 let exceptions from the user's code reach the caller as thrown`

### Task 3: How a failed fill leaves an existing collection (FU-03)

**Files:**
- Modify `src/Maviray.Mapper/IObjectMapper.cs`: the `<remarks>` of the two `Map` overloads that take a destination.
- Test: `tests/Maviray.Mapper.Tests/ExistingDestinationTests.cs`.

- [ ] **Step 1: Write the test** `Map_onto_an_existing_list_leaves_it_unchanged_when_an_element_fails_to_map`.

  **Fixtures:**
  - `Item { int Id }`.
  - `CheckedItem`: a class with a ctor `(int id)` that throws `ArgumentOutOfRangeException` for a negative `id`, and `int Id { get; }`.

  **The test:** use a mapper with no profile.
  ```csharp
  var existing = new List<CheckedItem> { new(1) };
  var act = () => mapper.Map(new List<Item> { new() { Id = 2 }, new() { Id = -1 } }, existing);
  act.Should().Throw<ArgumentOutOfRangeException>();
  existing.Should().ContainSingle().Which.Id.Should().Be(1);
  ```
- [ ] **Step 2: Run.** Expected: PASS, 109. It pins behaviour that exists, and Task 2 made the exception arrive unwrapped.
- [ ] **Step 3: Docs.** Append to both `<remarks>`: "Every element is mapped before an existing collection is cleared, so when an element fails to map, `destination` is left as it was. When the collection's own `Add` throws, it is left cleared and partly filled." Write `destination` as `<paramref name="destination"/>`.
- [ ] **Step 4: Run all, then commit.** Expected: `0 Warning(s)`, and PASS, 109. Commit: `#17 document how a failed fill leaves an existing collection`.
- [ ] **Step 5: Show that the test can fail.**
  1. Temporarily add `TryFill(destination, elementType, new ArrayList());` as the first line of `CollectionMapper.Map`. It clears the destination before any element is mapped.
  2. Run. Expected: FAIL, `Map_onto_an_existing_list_leaves_it_unchanged_when_an_element_fails_to_map`.
  3. `git checkout -- src/Maviray.Mapper/Internal/CollectionMapper.cs`.
  4. Record the result in the ledger.

### Task 4: Tests for behaviour that has none (FU-04)

**Files:**
- Test: `tests/Maviray.Mapper.Tests/NullSourceTests.cs`, `PublicApiNullabilityTests.cs` and `NullableStructDestinationTests.cs`.

- [ ] **Step 1: Write the tests.**

  **Null sources,** in `NullSourceTests`, with the existing `ItemProfile`. These pin the doc sentences:
  ```csharp
  // Map_with_options_of_a_null_source_gives_null_or_the_default
  mapper.Map<ItemDto>(null, options => options.Items["k"] = "v").Should().BeNull();
  mapper.Map<int>(null, options => { }).Should().Be(0);
  mapper.Map<Item?, ItemDto>(null, options => { }).Should().BeNull();

  // Map_onto_a_destination_with_options_of_a_null_source_returns_the_destination_unchanged
  var existing = new ItemDto { Id = 7 };
  mapper.Map<Item?, ItemDto>(null, existing, options => { }).Should().BeSameAs(existing);
  existing.Id.Should().Be(7);

  // Non_generic_Map_of_a_null_source_gives_null
  mapper.Map(null, typeof(Item), typeof(ItemDto)).Should().BeNull();
  ```

  **The sweep,** in `PublicApiNullabilityTests`. Replace `Every_other_reference_in_the_public_API_is_not_null` with `Every_reference_in_the_public_API_is_not_null_except_the_nullable_ones`.
  - **What it reads:** declared methods, constructors and properties, through the `BindingFlags` `NonPublic` flag as well. It keeps those whose method or accessor is `IsPublic || IsFamily || IsFamilyOrAssembly`.
  - **How it walks:** `Walk(name, type, NullabilityInfo info)` records `(name, info.ReadState)` when `IsReference(type)`. It then recurses into `info.ElementType`, as `name + "[]"`, and into each `info.GenericTypeArguments[i]`, as `name + "<i>"`.
  - **Names:**
    - a parameter is `{DeclaringType.Name}.{Member.Name}({p.Name})`, with `return` when the name is null or empty;
    - a property is `{DeclaringType.Name}.{Name}`.
  - **Assert:** the names whose state isn't `NotNull` are exactly the list below, which the facts above already cover. Use `BeEquivalentTo`, a multiset.
    ```text
    ICtorParamConfigurationExpression`1.MapFrom(resolver)<1>
    ICtorParamConfigurationExpression`1.MapFrom(resolver)<2>
    IMappingOperationOptions.Items<1>
    IMemberConfigurationExpression`3.MapFrom(resolver)<1>
    IMemberConfigurationExpression`3.MapFrom(resolver)<2>
    IObjectMapper.Map(return)
    IObjectMapper.Map(source)          (three times)
    IPathConfigurationExpression`3.MapFrom(resolver)<1>
    IPathConfigurationExpression`3.MapFrom(resolver)<2>
    ResolutionContext.Items<1>
    ```
  - **Assert:** it collected at least 74 positions. The public API has 74 today: 46 at the top level and 28 nested, with the 2 protected members included.

  **Nullable value destinations,** in `NullableStructDestinationTests`, with a mapper that has no profile and the existing `Status { Open, Shipped }`:
  ```csharp
  // A_nullable_enum_destination_maps_as_the_enum
  mapper.Map<Status?>(Status.Shipped).Should().Be(Status.Shipped);
  mapper.Map<Status?>("shipped").Should().Be(Status.Shipped);
  mapper.Map<Status?>(1).Should().Be(Status.Shipped);
  mapper.Map<Status?>(null).Should().BeNull();

  // A_nullable_Guid_destination_maps_as_the_Guid
  var id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");
  mapper.Map<Guid?>(id).Should().Be(id);
  mapper.Map<Guid?>("3f2504e0-4f89-11d3-9a0c-0305e82c3301").Should().Be(id);
  mapper.Map<Guid?>(null).Should().BeNull();

  // A_nullable_DateTime_destination_maps_as_the_DateTime
  var when = new DateTime(2026, 12, 3, 10, 30, 0, DateTimeKind.Utc);
  mapper.Map<DateTime?>(when).Should().Be(when);
  mapper.Map<DateTime?>(null).Should().BeNull();
  ```
- [ ] **Step 2: Run all.** Expected: `0 Warning(s)`, and PASS, 115. These pin behaviour that already exists.
- [ ] **Step 3: Commit.** `#17 test the behaviour that had no test`
- [ ] **Step 4: Show that each test can fail.** Make each break, run, then restore it with `git checkout -- <file>`. Record each result in the ledger.

  | Break | Expected to fail |
  | --- | --- |
  | `MapCore` throws `InvalidOperationException("probe")` at its `source == null` check | the 3 null-source tests, and the 3 nullable value tests (their null case) |
  | The MP-15 redirect in `MapCore` returns `null` instead of recursing | the 3 nullable value tests |
  | Remove `ResolutionContext.Items<1>` from the sweep's list | the sweep, which names `ResolutionContext.Items<1>` |
  | Drop `BindingFlags.NonPublic` from the sweep | the sweep, whose floor sees 73 |

### Task 5: Records and the pull request

**Files:**
- Create `docs/releases/0.2.0/execution-logs/2026-12-03-issue-17-nullable-map-and-exceptions.md`.
- Modify `docs/releases/0.2.0/README.md`.
- Add this plan.

- [ ] **Step 1: Write the execution log:** the commits, the test counts, the results of the breaks, every ruling, and later the review.
- [ ] **Step 2: Update the #17 row of the release index:** "In review, 2026-12-03", with links to the plan and the log.
- [ ] **Step 3: Commit.** `#17 record the plan and the log`
- [ ] **Step 4: Final review, then push and open the PR into `develop`.**
  - **The PR body** states both behaviour changes:
    - FU-01, including that a configured `T?` map still comes first;
    - FU-02, including the profile constructor case.
  - **Checks:** *Build and test* must pass.
  - **After the merge:** close #17 by hand. A merge into `develop` doesn't close it.
