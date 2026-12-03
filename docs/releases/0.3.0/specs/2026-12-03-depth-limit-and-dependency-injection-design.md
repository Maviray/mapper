# Depth limit and dependency injection: design

**Status:** approved, 2026-12-03. Release 0.3.0. Work items: [#24](https://github.com/Maviray/mapper/issues/24) (the nesting limit) and [#25](https://github.com/Maviray/mapper/issues/25) (the DI package).

## Intent

Two roadmap items that make the mapper easier to adopt in real applications.

1. **A configurable nesting limit.** Today the mapper stops every graph deeper than 10 levels with `MappingRecursionException`. That guard turns a reference cycle into an exception instead of a stack overflow, which would end the process. But 10 levels is too few for some legitimate graphs, such as category trees, threaded comments and organisation charts, and nothing lets an application raise it.
2. **A dependency-injection package.** Most .NET applications get their services from `Microsoft.Extensions.DependencyInjection`. Today each application writes its own registration for the mapper. A small companion package does it in one line, the way .NET developers expect from a library like this.

Decisions are made on what serves the library's users best. Before 1.0, a minor release may change behaviour.

## Goals, non-goals, anti-goals

**Goals:**
1. An application sets its own nesting limit, within a range that still prevents a stack overflow (NL-01, NL-02).
2. When the limit is hit, the exception tells the developer how to raise it (NL-03).
3. One call registers the mapper in an `IServiceCollection` (DI-02, DI-03).
4. A misconfigured map fails at startup, not on the first request (DI-03).

**Non-goals:**
- **Services inside maps.** Resolvers and converters that take services from the container were considered and left out by the maintainer on 2026-12-03, as option B. Maps stay free of the container.
- **A nesting limit per call or per map.**
- **Cycle-preserving mapping.** Mapping a cyclic graph by tracking references would be a separate feature.
- **Other containers,** such as Autofac. They can register the configuration themselves.

**Anti-goals:**
- A dependency in the core package. `Maviray.Mapper` keeps referencing only the .NET base class library.
- A limit that can be raised far enough to make a stack overflow possible again.
- Registration that hides a bad configuration until the first request.

## Constraints

- **The build rules hold:** .NET 10, analyzers at `10.0-recommended` with warnings as errors, nullable enabled, XML docs on every public member.
- **Versions:** both packages ship from this repository with the same version, through the existing workflows. The publish step already packs every packable project in the solution.
- **Tests first:** each behaviour lands after a test that fails without it.

## Approaches

The maintainer chose both on 2026-12-03.

| Item | Option | Trade-off | |
| --- | --- | --- | --- |
| Where the limit is set | **On the configuration, once** | One setting for the application, which is where a guard against cycles belongs | **Chosen** (NL-01) |
| | Per call, through `IMappingOperationOptions` | Every call site must know about it | |
| | Both | More surface for little gain | |
| When the DI package builds the mapper | **Inside `AddMapper`, at once** | A bad map fails at startup. Possible because the maps don't need the container. | **Chosen** (DI-03) |
| | On first use, through a factory | Errors surface on the first request | |
| | Microsoft's options pattern | Adds `Microsoft.Extensions.Options`, and is still built on first use | |

## Decisions: the nesting limit

**NL-01 · `MappingConfiguration.MaxDepth`.**
- **The property:** `public int MaxDepth { get; set; }`, on `MappingConfiguration`. It defaults to 10, today's fixed value.
- **The range:** 1 to 256. The setter throws `ArgumentOutOfRangeException` outside it. Its message states the range.
- **When it takes effect:** `CreateMapper()` reads it. A mapper keeps the limit it was created with, so changing `MaxDepth` later affects only mappers created after the change.
- **Why 256:** measured on a 1 MB thread stack with the guard turned off, a chain of objects overflowed between 1,200 and 1,400 levels, and a tree whose levels pass through a `List<T>` overflowed between 600 and 800. A ceiling of 256 keeps more than twice that margin for the deepest shape measured, plus room for the application's own frames.
- **The XML docs** of `MaxDepth` state the default, the range and why the ceiling exists.
- **A test proves the ceiling is safe** (the designer's call, after the builder check). On a thread with a 1 MB stack, it maps a 256-level tree whose levels pass through a `List<T>`, with `MaxDepth` at 256.

**NL-02 · What the limit means.** It works as the fixed 10 did. `MaxDepth` levels of nested objects map, one more level throws `MappingRecursionException`, and the exception's `MaxDepth` is the configured value. Collections don't count as a level, and nested objects inside them do.

**NL-03 · The exception says how to raise the limit.** This replaces the message pinned by MP-14. The new message is:

> Mapping exceeded the maximum recursion depth of {maxDepth} while mapping '{sourceType}' to '{destinationType}'. The object graph most likely contains a reference cycle, which this mapper can't map. If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).

MP-14 in the 0.1.0 spec gets a dated line that points here.

*2026-12-03: from 0.4.0, [RF-01](../../0.4.0/specs/2026-12-03-review-follow-ups-design.md) replaces the last sentence when `MaxDepth` is 256.*

**NL-05 · A stack check backs the limit.** Added 2026-12-03, after the review of #24.
- **The gap:** the ceiling was measured for one `List<T>` per level, but a level can pass through any number of nested collections. The review measured a tree whose levels each pass through four nested lists, bound to a constructor. At `MaxDepth = 256` it overflowed a 1 MB stack and ended the process. Two older paths overflowed at any `MaxDepth`:
  - a converter that calls back into the mapper;
  - a collection that contains itself.
- **The change:** every step of the mapper calls `RuntimeHelpers.EnsureSufficientExecutionStack()`. When the stack runs short, mapping throws `InsufficientExecutionStackException`, which can be caught. It never overflows the stack.
- **Why it is in 0.3.0:** the anti-goal above rules out a limit that makes a stack overflow possible again.
- **The docs:** the `MaxDepth` remarks and the `IObjectMapper` remarks name the exception.
- **Tests:** a tree on a 256 KB stack, and a converter that maps a cycle back through the mapper. Both crashed the test process before the change.

**NL-04 · The README.** "Not in scope" says that graphs deeper than `MaxDepth` (10 by default, up to 256) stop with `MappingRecursionException`. The roadmap row for a configurable nesting limit moves into 0.3.0.

## Decisions: the dependency-injection package

**DI-01 · The package.**
- **Location:** `src/Maviray.Mapper.DependencyInjection/`, with the package id `Maviray.Mapper.DependencyInjection`.
- **References:** the `Maviray.Mapper` project. It is packed as a dependency on `Maviray.Mapper` of the same version or later, which is NuGet's default range (the designer's call). The package calls only `FromAssemblies`, `AssertConfigurationIsValid` and `CreateMapper`.
- **Its one third-party dependency:** `Microsoft.Extensions.DependencyInjection.Abstractions` 10.0.0. That is the lowest version for `net10.0`, so an application on a newer version keeps it.
- **Settings:** it shares `src/Directory.Build.props` (package metadata, MIT, Source Link, analyzers), with its own `Description` and `PackageTags`.

**DI-02 · The API.** The extension class `MapperServiceCollectionExtensions` lives in the namespace `Microsoft.Extensions.DependencyInjection`, so `AddMapper` appears without an extra `using`.

```csharp
public static IServiceCollection AddMapper(this IServiceCollection services, params Assembly[] assemblies);
public static IServiceCollection AddMapper(this IServiceCollection services, MappingConfiguration configuration);
```

- **The assemblies overload:**
  - builds the configuration with `MappingConfiguration.FromAssemblies(assemblies)`;
  - calls `AssertConfigurationIsValid()`;
  - registers the result.
- **The configuration overload** registers the configuration it is given, as it is. That's the way to:
  - set `MaxDepth`;
  - pass profiles directly, or profiles with constructor arguments;
  - skip the check.

  Its XML docs say that it doesn't call `AssertConfigurationIsValid()`, and that the caller can.
- **Both:**
  - throw `ArgumentNullException` for a null `services`, `assemblies` or `configuration`;
  - return `services` for chaining.
- **Nothing to scan** (the designer's call, after the builder check):
  - the assemblies overload throws `ArgumentException` when it gets no assemblies;
  - it throws `InvalidOperationException` when they contain no profile.

  Either case would register a mapper that maps by name only, which hides a missing map until the first request. An application that wants that passes `new MappingConfiguration()` to the configuration overload.

No other public type is added.

**DI-03 · What registration does.**
- **When:** the configuration is built and checked inside `AddMapper`, so an invalid map throws while the application starts.
- **What is registered:** two singletons, both as instances:
  - the `MappingConfiguration`;
  - the `IObjectMapper` from its `CreateMapper()`.

  The mapper is thread-safe: each call gets its own `ResolutionContext`.
- **Calling `AddMapper` again,** or calling it after something else registered `IObjectMapper`, throws `InvalidOperationException`. The message says that `IObjectMapper` is already registered.
  - Only a registration without a service key counts (the designer's call). A keyed `IObjectMapper` doesn't block `AddMapper`.

*2026-12-03: from 0.4.0, [RF-04](../../0.4.0/specs/2026-12-03-review-follow-ups-design.md) adds that `AddMapper` throws when a `MappingConfiguration` is already registered, and RF-05 replaces the `IObjectMapper` message.*

**DI-04 · Tests.**
- **The project:** `tests/Maviray.Mapper.DependencyInjection.Tests`. It references the package project and `Microsoft.Extensions.DependencyInjection`, the container, so it can resolve services.
- **What the tests cover:**
  - resolving `IObjectMapper` as the same instance each time;
  - mapping with profiles found in the scanned assembly;
  - an invalid profile throwing during `AddMapper`;
  - the configuration overload keeping the given `MaxDepth` and skipping the check;
  - a second `AddMapper` throwing;
  - no assemblies, and assemblies with no profile, throwing;
  - the null-argument checks.
- **Profiles in the test assembly:** scanning finds every profile in it, so an invalid profile adds its map only while one test switches it on. That's the `AsyncLocal` pattern from 0.2.0.
- **The dependency rule:** a test pins that the package's assembly references only the .NET runtime, `Maviray.Mapper` and `Microsoft.Extensions.DependencyInjection.Abstractions`.

**DI-05 · Docs.**
- **The README:**
  - *Getting started* shows `services.AddMapper(typeof(Program).Assembly)`;
  - *Architecture* and *Repository layout* list the new package and its tests;
  - the dependency policy now reads: the core package references nothing beyond the base class library, and the DI package references only Microsoft's DI abstractions.
- **`docs/versions-and-packages.md`** says that the repository publishes two packages with one version.

## Tracking and release

- **Issues:** two, in the `v0.3.0` milestone, done in this order:
  1. the nesting limit (NL-01 to NL-04);
  2. the DI package (DI-01 to DI-05), whose tests use `MaxDepth`.
- **Records:** each item has a plan, a log and a pull request into `develop`. This design rides on the first branch, with the 0.3.0 index row recording #22 as merged in #23.
- **Release:** 0.3.0 then follows the 0.2.0 flow.

## Left to the builder

- **How `ObjectMapper` receives the limit.** A constructor parameter is the obvious way.
- **Where `MaxDepth` is validated,** as long as the setter throws.
- **Tests:** names, fixtures, and how the depth tests build graphs of a given depth. The existing `NestingLimitTests` have a helper.
- **The csproj details** of the new projects, following the existing ones.
- **Whether the DI test project shares fixtures** with the core tests. The default is that it doesn't.
