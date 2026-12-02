# Issue 7: Annotate for nullable reference types. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the library builds with nullable reference types and no relaxation, its public API states the null contract of MP-04, and its doc comments describe the 0.1.0 behaviour. The engine's behaviour doesn't change, except that the message of `MappingRecursionException` now reads correctly.

**Architecture:** First, pins for the null inputs the annotations will describe. They pass before and after, which shows behaviour is unchanged. Then a reflection test reads the public API's annotations through the BCL's `NullabilityInfoContext`. It fails while the library is oblivious, because every state reads `Unknown`. The annotation of the whole library makes it pass, in one commit, since a `?` can't compile while the project disables nullable. Last, the doc comments, which no test checks: each changed sentence names the test that backs it.

**Tech Stack:** .NET 10, C# nullable reference types, `System.Reflection.NullabilityInfoContext`, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Mapper port design](../specs/2026-12-02-mapper-port-design.md), decisions MP-03 step 3, MP-04, MP-05 and MP-08. The doc comments also cover MP-13, left from the review of #6. MP-14, added in Task 5, records the maintainer's ruling of 2026-12-02 to correct the exception message in #7.

**Before you start:** PR #10 (issue #6) is merged. Cut `feature/7-nullable-annotations` from `develop` (e24f35a). The suite has 63 tests.

## Global Constraints

- **Behaviour is unchanged** (Goal 1), apart from the exception message that Task 4 corrects (MP-14). An annotation edit changes no runtime path:
  - no new `?? throw`, guard or exception;
  - no null check removed, even one the compiler now calls unnecessary. MP-04: "Where the engine tolerates a null input today, such as a null profile in the list, it keeps tolerating it. Only the annotation says not to pass one."
- **No relaxation anywhere in `src/`:**
  - the `<Nullable>disable</Nullable>` group and its comment leave `Maviray.Mapper.csproj`;
  - no `#nullable disable`, `#pragma warning disable`, `NoWarn` or `SuppressMessage` takes their place.
- **MP-05, `!` only where the engine has just established that the value isn't null.** In this engine that means:
  - after a check the compiler can't follow, such as a `Where` filter or `IsArray` before `GetElementType()`;
  - a reflection lookup of a member that the BCL type declares, such as `ICollection<T>.Add`;
  - `Activator.CreateInstance` of a type already checked for a public parameterless constructor.
- **Tests get annotation-only edits,** such as `!`, `?` or a nullable cast. No assertion changes (MP-03). New tests follow the #6 conventions:
  - namespace `Maviray.Mapper.Tests`, one public class per file;
  - private nested fixtures, AwesomeAssertions, sentence names;
  - every profile constructs without throwing.
- Public names don't change (MP-02), and no public type or member is added. Nothing private is named (MP-08).
- Commits are signed, staged by path, with subjects starting `#7`. Each commit builds and passes the suite.

## Review Focus

1. **A null check that the compiler now calls unnecessary gets removed or turned into a throw.** Expected: the configuration still accepts these, and the mapper still accepts these:
   - configuration: a null profile in the list, a null profile list, a null assembly, a null assembly array;
   - mapper: a null options delegate, a null `sourceType` on the non-generic `Map`.

   Pinned by Task 1, tests 1 to 6.
2. **A resolver returns null for a value-type member.** Expected: the member keeps its value, because null can't be assigned to it. Pinned by Task 1, `A_resolver_returning_null_leaves_a_value_type_member_unchanged`.
3. **A per-call item is null.** Expected: the resolver receives null. Pinned by Task 1, `A_null_item_reaches_the_resolver`.
4. **A caller maps a non-null source and still has to write `!`.** Expected: no `!` with any of the seven `Map` overloads. Pinned in two ways:
   - Task 2, `Map_returns_null_only_for_a_null_source_or_destination`;
   - every existing test that dereferences a `Map` result, which compiles with warnings as errors.
5. **A doc comment promises behaviour that no test pins,** such as `ConvertUsing` with an existing destination, or thread safety. Expected: every sentence that Task 3 changes is backed by the test named for it in Task 3's table. The reviewer checks each one.

---

### Task 1: Pin the null inputs the annotations describe

**Files:** Create `tests/Maviray.Mapper.Tests/NullContractTests.cs`.

**Interfaces:** None. The tests use the public API as it is.

- [ ] **Step 1: Write the pins.**

  **Fixtures:**
  - `Src { string Name }` and `Dest { string Name }`. `NamePrefixProfile` maps `Src → Dest` with `ForMember(d => d.Name, o => o.MapFrom(s => "profile:" + s.Name))`.
  - `ScopeSrc { }` and `ScopeDest { string? Scoped }`. `NullItemProfile` uses `ForMember(d => d.Scoped, o => o.MapFrom((_, ctx) => ctx.Items["scope"] ?? "none"))`.
  - `CountSrc { }` and `CountDest { int Count }`. `NullResolverProfile` uses `ForMember(d => d.Count, o => o.MapFrom((_, _) => null))`. Use the two-argument overload: a one-argument lambda that returns `null` is ambiguous between `MapFrom(Func)` and `MapFrom(Expression)`.

  **Tests:**
  1. `A_null_profile_in_the_list_is_skipped`: with `new MappingConfiguration(new NamePrefixProfile(), null!)`, `Map<Dest>(new Src { Name = "n" }).Name` is `"profile:n"`.
  2. `A_null_profile_list_gives_a_configuration_without_maps`: with `new MappingConfiguration((IEnumerable<MappingProfile>)null!)`, the same call gives `"n"` by convention.
  3. `FromAssemblies_skips_a_null_assembly`: with `MappingConfiguration.FromAssemblies(null!, typeof(NullContractTests).Assembly)`, the call gives `"profile:n"`.
  4. `FromAssemblies_with_a_null_array_gives_a_configuration_without_maps`: with `MappingConfiguration.FromAssemblies((Assembly[])null!)`, the call gives `"n"`.
  5. `Map_with_a_null_options_delegate_maps_as_without_options`: with a `NamePrefixProfile` mapper, `Map<Dest>(new Src { Name = "n" }, null!).Name` is `"profile:n"`.
  6. `Non_generic_Map_with_a_null_source_type_uses_the_runtime_type`: with a `NamePrefixProfile` mapper, `Map(new Src { Name = "n" }, null!, typeof(Dest))` is a `Dest` whose `Name` is `"profile:n"`.
  7. `A_null_item_reaches_the_resolver`: `Map<ScopeDest>(new ScopeSrc(), opts => opts.Items["scope"] = null).Scoped` is `"none"`.
  8. `A_resolver_returning_null_leaves_a_value_type_member_unchanged`: mapping `new CountSrc()` onto `existing = new CountDest { Count = 5 }` returns `existing`, and its `Count` is still `5`.
- [ ] **Step 2: Run them.** `dotnet test -c Release`. Expected: PASS, 71 tests. These are pins of the oblivious engine. **A pin that fails stops the work:** report it to the maintainer (MP-07).
- [ ] **Step 3: Commit.** `#7 pin the null inputs the annotations describe`

### Task 2: Annotate the library and remove the relaxation

**Files:**
- Create `tests/Maviray.Mapper.Tests/PublicApiNullabilityTests.cs`.
- Modify `src/Maviray.Mapper/Maviray.Mapper.csproj`, the ten public files in `src/Maviray.Mapper/`, and the engine files that the build lists. On 2026-12-02 a build with nullable enabled listed 67 warnings in 13 files: CollectionMapper, CtorParamConfiguration, MappingConfiguration, MappingExpression, MemberConfiguration, ObjectMapper, PathConfiguration, ReflectionHelper, TypeConversion, TypeMap, TypeMapConfiguration, TypeMapFactory and TypePair.
- Modify `tests/Maviray.Mapper.Tests/ContextFlowTests.cs` and `ContextTests.cs` (annotation only).

**Interfaces.** The public API, exactly as MP-04 states it:

```csharp
// IObjectMapper. Each overload's return also carries [return: NotNullIfNotNull(nameof(source))].
// The two overloads that take a destination also carry [return: NotNullIfNotNull(nameof(destination))].
TDestination? Map<TDestination>(object? source);
TDestination? Map<TDestination>(object? source, Action<IMappingOperationOptions> configureOptions);
TDestination? Map<TSource, TDestination>(TSource source);
TDestination? Map<TSource, TDestination>(TSource source, Action<IMappingOperationOptions> configureOptions);
TDestination? Map<TSource, TDestination>(TSource source, TDestination destination);
TDestination? Map<TSource, TDestination>(TSource source, TDestination destination, Action<IMappingOperationOptions> configureOptions);
object? Map(object? source, Type sourceType, Type destinationType);

// On IMemberConfigurationExpression, ICtorParamConfigurationExpression and IPathConfigurationExpression:
void MapFrom(Func<TSource, object?> resolver);
void MapFrom(Func<TSource, ResolutionContext, object?> resolver);

// IMappingOperationOptions.Items, ResolutionContext.Items, and ResolutionContext's internal constructor:
IDictionary<string, object?> Items { get; }
```

**Every other reference in the public API is non-nullable.** That covers the profiles, assemblies, delegates, expressions, `ctorParamName`, and the two `Type` arguments of the non-generic `Map`. The engine tolerates a null `sourceType` today (Task 1, test 6). It keeps tolerating it, but the annotation doesn't invite it: a caller always has the type.

`ObjectMapper` takes the same nullable types. The attributes go on `IObjectMapper`, which is all a caller sees, because `ObjectMapper` is internal. The compiler requires neither placement.

**Interfaces.** Internal types that cross files:
- `NullSafeExpressionRewriter.Rewrite<TSource, TSourceMember>(…)` returns `Expression<Func<TSource, object?>>`.
- `MemberConfiguration`, `PathConfiguration` and `CtorParamConfiguration`:
  - `ValueResolver` is `Func<object, ResolutionContext, object?>?`;
  - `Condition`, where present, is `Func<object, bool>?`.
- `PropertyMap` and `PathMap`:
  - `SourceValueResolver` is `Func<object, ResolutionContext, object?>`;
  - `Condition` is `Func<object, bool>?`.
- `ConstructorParameterMap`:
  - `SourceValueResolver` is `Func<object, ResolutionContext, object?>?`, where null means no source member matched;
  - `DefaultValue` is `object?`.
- `TypeMap` and `TypeMapConfiguration`:
  - `CustomConverter` and `CustomConstructor` are `Func<object, object?>?`, because a boxed `TDestination` may be null;
  - `TypeMap.Constructor` is `ConstructorInfo?`.
- `ObjectMapper.MapCore(object? source, Type? declaredSourceType, Type destinationType, object? destination, ResolutionContext context)` returns `object?`.
- `CollectionMapper.Map(ObjectMapper mapper, object source, Type destinationType, object? destination, ResolutionContext context)` returns `object`.
- `TypeConversion.TryConvert(object? value, Type destinationType, out object? result)`. It returns `true` with a null `result` for a null value, so the out parameter takes no `NotNullWhen`.

- [ ] **Step 1: Write the failing test.** `PublicApiNullabilityTests`, with these helpers:
  - `Of(ParameterInfo)` and `Of(PropertyInfo)` each return `new NullabilityInfoContext().Create(…)`, one per call, because the context isn't thread-safe;
  - `MapOverloads()` returns `typeof(IObjectMapper).GetMethods()` named `Map`.

  ```csharp
  [Fact]
  public void Map_returns_null_only_for_a_null_source_or_destination()
  {
      var overloads = MapOverloads();
      overloads.Should().HaveCount(7);

      foreach (var map in overloads)
      {
          Of(map.ReturnParameter).ReadState.Should().Be(NullabilityState.Nullable, map.ToString());
          map.ReturnParameter.GetCustomAttributes<NotNullIfNotNullAttribute>().Select(a => a.ParameterName)
              .Should().BeEquivalentTo(
                  map.GetParameters().Select(p => p.Name).Where(name => name is "source" or "destination"),
                  map.ToString());
      }
  }

  [Fact]
  public void Map_accepts_a_null_object_source()
  {
      var sources = MapOverloads().Select(map => map.GetParameters()[0]).Where(p => p.ParameterType == typeof(object)).ToArray();
      sources.Should().HaveCount(3);
      sources.Should().OnlyContain(source => Of(source).ReadState == NullabilityState.Nullable);
  }

  [Fact]
  public void Resolvers_may_return_null()
  {
      var resolvers = new[] { typeof(IMemberConfigurationExpression<,,>), typeof(ICtorParamConfigurationExpression<>), typeof(IPathConfigurationExpression<,,>) }
          .SelectMany(type => type.GetMethods())
          .Where(method => method.Name == "MapFrom" && !method.IsGenericMethod)
          .Select(method => method.GetParameters()[0])
          .ToArray();
      resolvers.Should().HaveCount(6);
      // Last(), not [^1]: OnlyContain takes an expression tree, which can't hold an index-from-end.
      resolvers.Should().OnlyContain(resolver => Of(resolver).GenericTypeArguments.Last().ReadState == NullabilityState.Nullable);
  }

  [Fact]
  public void Items_values_may_be_null()
  {
      foreach (var items in new[] { typeof(IMappingOperationOptions).GetProperty("Items")!, typeof(ResolutionContext).GetProperty("Items")! })
      {
          var info = Of(items);
          info.ReadState.Should().Be(NullabilityState.NotNull);
          info.GenericTypeArguments[0].ReadState.Should().Be(NullabilityState.NotNull);
          info.GenericTypeArguments[1].ReadState.Should().Be(NullabilityState.Nullable);
      }
  }
  ```

  `Every_other_reference_in_the_public_API_is_not_null`:
  - **Source of members:** every exported type of the library assembly, read with `Public | Instance | Static | DeclaredOnly`.
  - **What it collects:**
    - the parameters of the methods (excluding `IsSpecialName`) and of the constructors;
    - the return parameters of the methods;
    - the properties.
  - **What it leaves out:**
    - any type that is a value type or a generic parameter;
    - the `source` parameters and the returns of `IObjectMapper.Map`, which the facts above cover.
  - **Assertion:** the names of the collected items whose `ReadState` isn't `NotNull` should be empty. Name each item, for example ``IMappingExpression`2.ForCtorParam(ctorParamName)``, so that a failure says where.
- [ ] **Step 2: Run it.** `dotnet test -c Release`. Expected: FAIL, the five new tests, with every state read as `Unknown` and no `NotNullIfNotNull` attributes. The other 71 pass.
- [ ] **Step 3: Remove the relaxation.** Delete the second `PropertyGroup` of `Maviray.Mapper.csproj`, with its comment.
- [ ] **Step 4: Annotate the public API** as the Interfaces block states, adding `using System.Diagnostics.CodeAnalysis;` where needed.
- [ ] **Step 5: Annotate the engine.** Run `dotnet build src/Maviray.Mapper -c Release -p:TreatWarningsAsErrors=false` and work through the CS86xx list. Apply the Interfaces block, MP-05, and the `!` rule in Global Constraints. A `Try…` out parameter that is non-null on success gets `[NotNullWhen(true)]`: `TryResolveMap`'s `map`, and `TryFill`'s `destination`. Then run `dotnet build src/Maviray.Mapper -c Release`. Expected: `0 Warning(s)`, `0 Error(s)`.
- [ ] **Step 6: Check for relaxations.** `git grep -nE "nullable disable|pragma warning|NoWarn|SuppressMessage|Nullable>disable" -- src`. Expected: no output.
- [ ] **Step 7: Edit the tests, annotation only.** Run `dotnet build -c Release`.
  - **Expected:** CS8600 at `ContextFlowTests.cs` lines 33, 40 and 46, and at `ContextTests.cs` line 14, because `Items` values are now `object?`. Change `(string)ctx.Items["scope"]` to `(string?)ctx.Items["scope"]` at each.
  - **Any other warning:** it gets an annotation-only edit and a ruling in the ledger.
- [ ] **Step 8: Run all tests.** `dotnet test -c Release`. Expected: PASS, 76.
- [ ] **Step 9: Commit.** Stage the csproj, the `src/` files you changed, the two edited test files and `PublicApiNullabilityTests.cs`. Subject: `#7 annotate the library for nullable reference types`.

### Task 3: Doc comments for the null contract and the 0.1.0 behaviour

**Files:** Modify `IObjectMapper.cs`, `IMappingExpression.cs`, `IMemberConfigurationExpression.cs`, `ICtorParamConfigurationExpression.cs`, `IPathConfigurationExpression.cs`, `IMappingOperationOptions.cs`, `ResolutionContext.cs` and `MappingConfiguration.cs`, all in `src/Maviray.Mapper/`.

**Interfaces:** None. Doc comments only, so no signature changes.

Each comment states the fact in the table, and nothing that no test pins. Don't claim thread safety, and don't describe `ConvertUsing` with an existing destination: neither is pinned.

| Where | What the comment says | Backed by |
| --- | --- | --- |
| `IObjectMapper` summary | Drop "It is the type consumers resolve from DI." A mapper comes from `MappingConfiguration.CreateMapper()`. | Every test that builds a mapper |
| The five `Map` overloads that create the destination | `<returns>`: the mapped object, or `default` (`null` for a reference type) when `source` is `null` | `NullSourceTests` |
| The two `Map` overloads that take a destination | `<returns>`: `destination`, mapped, or unchanged when `source` is `null`.<br>`<remarks>`: a destination that is a collection is cleared, filled and returned when it is a changeable `ICollection<T>` of the element type. An array or a read-only collection is left as it is, and a new collection is returned. | `ExistingDestinationTests` |
| `MapFrom(Expression)` on members, constructor parameters and paths | A null link in a chain makes the whole selector `null`.<br>Inside a nested lambda, a branch of a conditional, an operand of `??`, or the right operand of `&&` or `\|\|`, a null link gives the default of that part's type. So `src => src.Address!.City ?? "n/a"` still gives `"n/a"`.<br>The examples write `!` on a nullable member, as callers must. | `NullSafeSelectorTests` |
| `ForMember`'s `destinationMember` | A member of the destination itself, such as `dest => dest.FullName`. For a nested member, use `ForPath`.<br>`<exception cref="ArgumentException">` for a nested member. | `MemberSelectionTests` |
| `FromAssemblies` | Skips abstract types, open generic types, types without a public parameterless constructor, and null assemblies | `ProfileDiscoveryTests`, `NullContractTests` |
| `IMappingOperationOptions.Items`, `ResolutionContext.Items` | Values may be `null` | `NullContractTests.A_null_item_reaches_the_resolver` |

- [ ] **Step 1: Write the comments** as the table says.
- [ ] **Step 2: Build and run all tests.** `dotnet build -c Release` then `dotnet test -c Release --no-build`. Expected: `0 Warning(s)`, which shows that every `cref` resolves, and PASS, 76.
- [ ] **Step 3: Commit.** `#7 describe the null contract and the 0.1.0 behaviour in the doc comments`

### Task 4: Correct the recursion exception's message (MP-14)

**Files:** Modify `tests/Maviray.Mapper.Tests/NestingLimitTests.cs` and `src/Maviray.Mapper/MappingRecursionException.cs`.

**Interfaces:** None. The message text is the only change.

The current message ends "…most likely contains a reference cycle, which this mapper cannot map cyclic graphs." The new message keeps the first sentence and fixes only the grammar of the second:

`Mapping exceeded the maximum recursion depth of {maxDepth} while mapping '{sourceType}' to '{destinationType}'. The object graph most likely contains a reference cycle, which this mapper can't map.`

- [ ] **Step 1: Write the failing test.** Add `The_exception_message_names_the_pair_and_the_likely_cause` to `NestingLimitTests`:

  ```csharp
  var exception = act.Should().Throw<MappingRecursionException>().Which;   // act maps Chain(11), as in the test above
  exception.Message.Should().Be(
      $"Mapping exceeded the maximum recursion depth of 10 while mapping '{exception.SourceType}' to '{exception.DestinationType}'. " +
      "The object graph most likely contains a reference cycle, which this mapper can't map.");
  ```
- [ ] **Step 2: Run it.** `dotnet test -c Release`. Expected: FAIL, the new test only. The actual message ends "which this mapper cannot map cyclic graphs."
- [ ] **Step 3: Fix the message** in the `MappingRecursionException` constructor.
- [ ] **Step 4: Run all tests.** Expected: PASS, 77.
- [ ] **Step 5: Commit.** `#7 correct the message of MappingRecursionException`

### Task 5: Records and the pull request

**Files:**
- Create `docs/releases/0.1.0/execution-logs/2026-12-02-issue-7-nullable-annotations.md`.
- Modify `docs/releases/0.1.0/README.md` and `docs/releases/0.1.0/specs/2026-12-02-mapper-port-design.md`.
- Add this plan.

- [ ] **Step 0: Amend the spec.**
  - Add **MP-14**: the maintainer ruled under MP-07 on 2026-12-02 to correct the grammar of the `MappingRecursionException` message in #7, with the test and a line in the pull request. Quote the new message.
  - Add "amended … with MP-14" to the status line.

- [ ] **Step 1: Write the execution log.** For each task, give the commits, the test counts, and every ruling. Add the review section after the final review.
- [ ] **Step 2: Update the release index.**
  - **#6 row:** "Done, 2026-12-02, merged in [#10](https://github.com/Maviray/mapper/pull/10)", keeping the plan and log links.
  - **#7 row:** "In review, 2026-12-02", with plan and log links.
- [ ] **Step 3: Commit.** `#7 record the plan, the log and the MP-14 amendment`
- [ ] **Step 4: Final review, then push and open the PR into `develop`.** The PR body states three things:
  - **Behaviour:** unchanged, shown by the Task 1 pins and the suite.
  - **Public signatures:** what changed. The IL signatures don't change, because nullable annotations are attributes. A caller with nullable enabled gets warnings only where it passes or reads null.
  - **Doc comments:** they now describe the MP-13 behaviour.
  - **Exception message:** the message of `MappingRecursionException` reads correctly (MP-14). It is the only behaviour change.

  *Build and test* must pass.
