# Issue 25: Add a dependency-injection package. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a new package, `Maviray.Mapper.DependencyInjection`. In it, `services.AddMapper(assemblies)` builds and checks the configuration at startup, and registers it and `IObjectMapper` as singletons. `services.AddMapper(configuration)` registers a configuration the application built itself.

**Architecture:**
- **The package:** a second library project in `src/`. It shares `src/Directory.Build.props`, and references the core project and `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0.
- **Its code:** one static class with two extension methods. Everything happens inside `AddMapper`, and the container only hands out the two instances.
- **Its tests:** a second test project, with the DI container, resolves the registered services.

**Tech Stack:** .NET 10, Microsoft.Extensions.DependencyInjection 10.0.0, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Depth limit and dependency injection](../specs/2026-12-03-depth-limit-and-dependency-injection-design.md), decisions DI-01 to DI-05.

**Before you start:**
- **Branch:** `feature/25-dependency-injection-package`, cut from `develop` after #24 (PR #26) has merged. It uses `MappingConfiguration.MaxDepth`.
- **Suite:** 136 tests.
- **This plan:** it is in the working tree, and Task 4 commits it.
- **The README (DI-05's README part):** it changes on `release/v0.3.0`, as NL-04 does.

## Global Constraints

- **The core stays dependency-free.** `Maviray.Mapper` gains no package reference, and `LibraryAssemblyTests` keeps passing.
- **The DI package's references:**
  - the `Maviray.Mapper` project, packed as `>=` the same version, which is NuGet's default;
  - `Microsoft.Extensions.DependencyInjection.Abstractions` `10.0.0`.

  Nothing else.
- **The public API is exactly** `MapperServiceCollectionExtensions`, in the namespace `Microsoft.Extensions.DependencyInjection`, with the two `AddMapper` overloads of DI-02. There is no other public type.
- **The build rules hold** through `src/Directory.Build.props`: analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. The test project uses `tests/Directory.Build.props`.
- **Tests:** private nested fixtures, AwesomeAssertions, and sentence names. Every profile in the test assembly constructs without throwing and is valid unless a test arms it.
- **Commits** are signed, staged by path, and start `#25`. Nothing private is named (MP-08).
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **`MaxDepth` changed after `AddMapper(configuration)`.** Expected: no effect, because the mapper was created inside `AddMapper`. The XML docs say to set it before the call. Pinned by Task 2.
2. **An `IObjectMapper` the application registered itself.** Expected:
   - a non-keyed registration makes `AddMapper` throw;
   - a keyed one doesn't.

   Pinned by Task 1.
3. **Resolving inside a scope.** Expected: the same singleton instances as from the root provider. Pinned by Task 1.
4. **An array that holds only `null` assemblies.** Expected: `FromAssemblies` skips nulls, so it counts as "no profile" and throws `InvalidOperationException`. Pinned by Task 1.

---

### Task 1: The package and `AddMapper(params Assembly[])` (DI-01 to DI-04)

**Files:**
- Create `src/Maviray.Mapper.DependencyInjection/Maviray.Mapper.DependencyInjection.csproj`:
  - `PackageId` `Maviray.Mapper.DependencyInjection`;
  - `Description`: "Registers Maviray.Mapper in Microsoft.Extensions.DependencyInjection: one call finds your profiles, checks them at startup and registers IObjectMapper.";
  - `PackageTags` `mapper;mapping;object-mapper;dependency-injection;maviray`;
  - a `ProjectReference` to `../Maviray.Mapper/Maviray.Mapper.csproj`;
  - a `PackageReference` to `Microsoft.Extensions.DependencyInjection.Abstractions`.
- Create `src/Maviray.Mapper.DependencyInjection/MapperServiceCollectionExtensions.cs`.
- Create `tests/Maviray.Mapper.DependencyInjection.Tests/Maviray.Mapper.DependencyInjection.Tests.csproj`. It copies the core test project's references, and adds a `ProjectReference` to the new package and a `PackageReference` to `Microsoft.Extensions.DependencyInjection`.
- Create `tests/Maviray.Mapper.DependencyInjection.Tests/AddMapperTests.cs` and `DependencyInjectionAssemblyTests.cs`.
- Modify:
  - `Directory.Packages.props`: add a "Libraries" group with `Microsoft.Extensions.DependencyInjection.Abstractions` `10.0.0`, and add `Microsoft.Extensions.DependencyInjection` `10.0.0` to the test group;
  - `Maviray.Mapper.slnx`: add both projects to their folders.

**Interfaces:**
- Produces:
  - `public static IServiceCollection AddMapper(this IServiceCollection services, params Assembly[] assemblies)`;
  - a private `ThrowIfMapperRegistered(IServiceCollection)`, which Task 2 reuses.

- [ ] **Step 1: Create the two projects with no code,** and add them to the solution and to `Directory.Packages.props`. Run `dotnet build -c Release`. Expected: 0 warnings, 0 errors.
- [ ] **Step 2: Write the tests.**

  **Fixtures in `AddMapperTests`:**
  - `Item { string Name }` and `ItemDto { string Label }`. `ItemProfile` maps them with `ForMember(d => d.Label, o => o.MapFrom(s => "item:" + s.Name))`.
  - `BrokenDto { string Missing }`. `InvalidWhenArmedProfile` calls `CreateMap<Item, BrokenDto>()` only while a `private static readonly AsyncLocal<bool> InvalidProfileArmed`, on the test class, is true. An armed test resets it in `finally`.
  - `Scanned()` returns `typeof(AddMapperTests).Assembly`.

  ```csharp
  // AddMapper_registers_a_mapper_that_maps_with_the_profiles_it_finds
  var provider = new ServiceCollection().AddMapper(Scanned()).BuildServiceProvider();
  provider.GetRequiredService<IObjectMapper>().Map<ItemDto>(new Item { Name = "a" }).Label.Should().Be("item:a");

  // The_mapper_and_its_configuration_are_singletons (Review Focus 3)
  // Resolved twice from the root provider and once from CreateScope().ServiceProvider: IObjectMapper is the same
  // instance each time (BeSameAs), and so is MappingConfiguration.

  // An_invalid_profile_throws_while_AddMapper_runs
  // With InvalidProfileArmed set: new ServiceCollection().AddMapper(Scanned()) throws InvalidOperationException
  // with the message "Mapping configuration is invalid*".

  // AddMapper_with_no_assemblies_throws
  ((Action)(() => new ServiceCollection().AddMapper())).Should().Throw<ArgumentException>();

  // AddMapper_with_assemblies_that_hold_no_profile_throws (Review Focus 4 for the second line)
  ((Action)(() => new ServiceCollection().AddMapper(typeof(object).Assembly)))
      .Should().Throw<InvalidOperationException>().WithMessage("*no*profile*");
  ((Action)(() => new ServiceCollection().AddMapper(new Assembly[] { null! })))
      .Should().Throw<InvalidOperationException>().WithMessage("*no*profile*");

  // AddMapper_rejects_null_arguments
  ((Action)(() => ((IServiceCollection)null!).AddMapper(Scanned()))).Should().Throw<ArgumentNullException>();
  ((Action)(() => new ServiceCollection().AddMapper((Assembly[])null!))).Should().Throw<ArgumentNullException>();

  // A_second_AddMapper_throws
  var services = new ServiceCollection().AddMapper(Scanned());
  ((Action)(() => services.AddMapper(Scanned())))
      .Should().Throw<InvalidOperationException>().WithMessage("*IObjectMapper*already registered*");

  // AddMapper_after_another_IObjectMapper_registration_throws (Review Focus 2)
  // services.AddSingleton<IObjectMapper>(new MappingConfiguration().CreateMapper()), then AddMapper: same exception.

  // A_keyed_IObjectMapper_does_not_block_AddMapper (Review Focus 2)
  // services.AddKeyedSingleton<IObjectMapper>("other", new MappingConfiguration().CreateMapper()), then AddMapper
  // doesn't throw, and the non-keyed IObjectMapper resolves.
  ```

  **`DependencyInjectionAssemblyTests.ReferencesOnlyTheRuntimeTheCoreAndTheDependencyInjectionAbstractions`:** model it on `LibraryAssemblyTests`. The references that aren't in the runtime directory are exactly `Maviray.Mapper` and `Microsoft.Extensions.DependencyInjection.Abstractions`.
- [ ] **Step 3: Build.** Expected: it fails with CS1061, because `IServiceCollection` has no `AddMapper`.
- [ ] **Step 4: Implement `AddMapper(params Assembly[])`,** in this order:
  1. `ArgumentNullException.ThrowIfNull` for `services` and `assemblies`.
  2. An empty `assemblies` throws `ArgumentException("Pass at least one assembly that holds mapping profiles.", nameof(assemblies))`.
  3. `ThrowIfMapperRegistered(services)`. It throws `InvalidOperationException("An IObjectMapper is already registered. Call AddMapper once.")` when any descriptor has `ServiceType == typeof(IObjectMapper)` and `!IsKeyedService`.
  4. **The profile check.** If no type in the non-null assemblies is a profile, throw `InvalidOperationException("The assemblies hold no mapping profile. To map by member names only, pass new MappingConfiguration() to AddMapper.")`.
     - A profile is what `FromAssemblies` picks: non-abstract, not an open generic type, assignable to `MappingProfile`, with a public parameterless constructor.
     - Read types as `FromAssemblies` does, with `ReflectionTypeLoadException.Types` for assemblies that don't fully load.
     - **Why a separate check:** the core exposes no count of profiles. The DI package depends on any core of its version or later, so it must use only public API, never internals.
  5. `var configuration = MappingConfiguration.FromAssemblies(assemblies);`, then `configuration.AssertConfigurationIsValid();`.
  6. `services.AddSingleton(configuration);`, then `services.AddSingleton(configuration.CreateMapper());`, typed as `IObjectMapper`. Return `services`.

  **The XML docs** state:
  - what is registered, and that both are singletons;
  - that the configuration is checked inside the call, so an invalid map fails at startup;
  - the three exceptions;
  - that `AddMapper(configuration)` is the way to set `MaxDepth` or skip the check.
- [ ] **Step 5: Run all.** Expected: `0 Warning(s)`, and PASS, 146. That is 136 plus 10.
- [ ] **Step 6: Commit,** in two commits:
  - `#25 add the dependency-injection package and its test project`: the csproj files, the slnx and `Directory.Packages.props`;
  - `#25 register the mapper from the profiles in the given assemblies`: the code and the tests.

### Task 2: `AddMapper(MappingConfiguration)` (DI-02, DI-03)

**Files:**
- Modify `src/Maviray.Mapper.DependencyInjection/MapperServiceCollectionExtensions.cs`.
- Test: `tests/Maviray.Mapper.DependencyInjection.Tests/AddMapperTests.cs`.

**Interfaces:**
- Consumes `ThrowIfMapperRegistered` from Task 1.
- Produces `public static IServiceCollection AddMapper(this IServiceCollection services, MappingConfiguration configuration)`.

- [ ] **Step 1: Write the tests.** The fixtures are `Node { Node? Child }` and `NodeDto { NodeDto? Child }`, mapped by convention, with a `Chain(int)` helper as in `NestingLimitTests`.

  ```csharp
  // AddMapper_with_a_configuration_registers_it_as_given
  // A configuration built from an armed InvalidWhenArmedProfile: AddMapper(configuration) doesn't throw, because it
  // skips the check. The resolved MappingConfiguration is the same instance.

  // AddMapper_with_a_configuration_uses_its_MaxDepth
  var configuration = new MappingConfiguration { MaxDepth = 32 };
  var mapper = new ServiceCollection().AddMapper(configuration).BuildServiceProvider().GetRequiredService<IObjectMapper>();
  mapper.Map<NodeDto>(Chain(32)) maps, and Chain(33) throws MappingRecursionException with MaxDepth 32.

  // Changing_MaxDepth_after_AddMapper_has_no_effect (Review Focus 1)
  // Set MaxDepth = 32, call AddMapper(configuration), set MaxDepth = 5, then resolve: Chain(32) still maps.

  // AddMapper_rejects_a_null_configuration
  ((Action)(() => new ServiceCollection().AddMapper((MappingConfiguration)null!))).Should().Throw<ArgumentNullException>();
  ```
- [ ] **Step 2: Build.** Expected: it fails with CS1503 or a missing overload, because `AddMapper(MappingConfiguration)` doesn't exist.
- [ ] **Step 3: Implement:**
  1. `ArgumentNullException.ThrowIfNull` for `services` and `configuration`;
  2. `ThrowIfMapperRegistered`;
  3. register the configuration and `configuration.CreateMapper()` as in Task 1;
  4. return `services`.

  **The XML docs** say:
  - the configuration is registered as given, without `AssertConfigurationIsValid()`, which the caller can call;
  - `MaxDepth` must be set before the call, because the mapper is created inside it.
- [ ] **Step 4: Run all.** Expected: `0 Warning(s)`, and PASS, 150. That is 146 plus 4.
- [ ] **Step 5: Commit.** `#25 register a configuration the application built`

### Task 3: `docs/versions-and-packages.md` (DI-05)

**Files:** modify `docs/versions-and-packages.md`.

- [ ] **Step 1: Say that the repository publishes two packages,** `Maviray.Mapper` and `Maviray.Mapper.DependencyInjection`.
  - They have one version, and are published by the same run.
  - Both are attached to the GitHub release.
  - The DI package depends on `Maviray.Mapper` of the same version or later.

  Update the status date.
- [ ] **Step 2: Commit.** `#25 say that the repository publishes two packages`

### Task 4: Records and the pull request

**Files:**
- Create `docs/releases/0.3.0/execution-logs/2026-12-03-issue-25-dependency-injection-package.md`.
- Modify `docs/releases/0.3.0/README.md`: the #24 row ("Done, merged in #26") and the #25 row.
- Add this plan.

- [ ] **Step 1: Write the execution log.**
- [ ] **Step 2: Update the index rows.**
- [ ] **Step 3: Commit.** `#25 record the plan and the log`
- [ ] **Step 4: Final review, then push and open the PR into `develop`.**
  - **The PR body** shows the API, and states that the README follows on the release branch.
  - **Checks:** *Build and test* must pass.
  - **After the merge:** close #25 by hand.
