# Maviray.Mapper

An in-memory object mapper for .NET. You declare maps in profiles with a fluent API that will feel familiar to AutoMapper users, and the mapper copies values between objects: entities to DTOs and back, records and other immutable types, nested objects and collections. It uses only the .NET base class library. An optional package registers it in Microsoft's dependency injection.

> **Status: 0.6.0.** It has the mapper described below, annotated for nullable reference types, with a test for every feature. Since 0.5.0, a configuration that would drop a value without an error fails instead, as early as it can: when it is declared, when the configuration is checked, or while mapping. 0.6.0 does the same for members the constructor sets and for `ForPath` paths, and its messages write types as C# does and say why an object can't be created. Each message names the fix. Before 1.0, a minor release may still change the public API.
>
> **Upgrading from 0.5.0:**
> - Some configurations that 0.5.0 accepted while dropping a value now fail `AssertConfigurationIsValid`, or throw when `ForCtorParam` or `ForPath` is declared. Run the check, and map one object of each `ForPath` map in a test.
> - Mapping onto an existing object now writes the members its constructor sets, such as an entity's `Id`, unless the member's type can't hold the parameter's value. `Ignore` keeps such a member, but also passes the parameter's default when the same map creates an object, so map updates from a source type of their own.
> - Some messages read differently, so update a test that compares one exactly.

## Why

- **No third-party dependency.** The core package uses only the .NET base class library, so no mapping package or its licence terms reach your domain or application code. The optional dependency-injection package adds only Microsoft's DI abstractions.
- **A familiar API.** Profiles, `CreateMap`, `ForMember` and `ReverseMap` have the shape many .NET teams already know.
- **Honest about null.** The API is annotated for nullable reference types. Map a non-null object and you get a non-null result, with no `!` and no null check.
- **Fails fast and plainly.**
  - `AssertConfigurationIsValid()` checks every map at startup.
  - A reference cycle, or a graph nested deeper than the limit you set, stops with a catchable `MappingRecursionException`. A graph too big for the thread's stack stops with `InsufficientExecutionStackException`. Neither ends the process with a stack overflow.
  - An exception thrown by your own code, such as a constructor that validates its arguments, reaches you as thrown. It isn't wrapped in a `TargetInvocationException`.
- **Small and MIT licensed.** One assembly with a deliberately small API surface, and an optional one for dependency injection.

## What it covers

- **Profiles.** Derive from `MappingProfile`, and declare maps with `CreateMap<TSource, TDestination>()`. Profiles are found by scanning assemblies, or passed in directly.
- **Member configuration.** `ForMember` with `MapFrom`, `Ignore` and `Condition`.
  - `MapFrom` expressions are null-safe. With a `null` `Address`, `src => src.Address!.City` gives `null` instead of throwing.
  - Write `!` after a nullable member, as here. An expression tree can't hold `?.`, and the mapper guards the chain anyway.
  - An explicit fallback still applies: `src => src.Address!.City ?? "n/a"` gives `"n/a"`.
  - `AssertConfigurationIsValid` reports a `ForMember` on a member the map can't set, such as a get-only property that isn't a parameter of the constructor the map uses, and one that gives no value, such as a `Condition` alone on a member the source doesn't have.
- **Records and immutable types.**
  - Constructor parameters are matched by name.
  - `ForCtorParam` maps the parameters that don't match. It needs `MapFrom`.
  - `ForMember` works on a member the constructor sets: `MapFrom` gives the parameter its value, `Ignore` passes the parameter's default, and a false `Condition` passes the default without computing the value.
  - `AssertConfigurationIsValid` reports a parameter that gets no value, and a `ForMember` and a `ForCtorParam` for the same member.
  - `ConstructUsing` takes over construction entirely.
- **Nested destinations.** `ForPath` maps into `dest => dest.Shipping.City`, and creates the intermediate objects on demand. The path is a chain of properties starting at the destination. Where it can't set the value, it throws instead of skipping it: when it is declared, for a path that doesn't start at the destination, a member with no setter or a member of a struct, and while mapping, for a `null` object it can't create and keep, such as one whose type has no public parameterless constructor. The message says why.
- **Reverse and custom maps.** `ReverseMap` creates the opposite map by convention. It is checked like any other map, so ignore or map the members it can't fill on the expression `ReverseMap()` returns. `ConvertUsing` replaces member-by-member mapping with your own function.
- **Convention maps.** Pairs you never declared, but whose members match by name, are mapped on demand, and the map is cached.
- **Collections and object graphs.**
  - Lists, arrays and nested objects are mapped recursively, up to 10 levels deep by default. `MaxDepth` raises the limit to as many as 256 levels, for a deep graph such as a category tree.
  - A nullable struct, such as `PointDto?`, maps as its struct does. An empty `CreateMap<Point, PointDto?>()` changes nothing. Configure it, for example with `ConvertUsing`, to map the nullable struct its own way.
- **Maps for base types.** A map declared for a base class or an interface is used for derived types.
- **Value conversions.**
  - Between nullable and non-nullable values, and between convertible types such as `int` and `long`.
  - Enums from numbers, and from text, ignoring case.
  - `Guid` from text.
  - Simple values (numbers, dates, enums and `Guid`) to text, in the invariant culture.
- **Per-call context.** Values passed in `Items` for one `Map` call reach context-aware resolvers anywhere in the graph.
- **Mapping onto an existing instance.** Members are overwritten, including those the constructor would set, and an existing list is cleared and filled. Every element is mapped first, so an element that fails to map leaves the list as it was. A non-generic `Map` handles types known only at run time.
- **Dependency injection.** `services.AddMapper(...)`, from the `Maviray.Mapper.DependencyInjection` package, finds the profiles, checks every map at startup, and registers the configuration and the mapper as singletons.

**Not in scope:**

- `IQueryable` projection (`ProjectTo`) or any translation to SQL. The mapper works on objects in memory.
- Cyclic object graphs, and graphs nested deeper than `MaxDepth` (10 by default, up to 256). The mapper stops with `MappingRecursionException`.
- Trimming and Native AOT. The engine reads and writes members through reflection, and compiles `MapFrom` expressions.

## Usage

`Order`, `OrderDto` and the other types in this sample are plain classes. `OrderSummary` is a record. This sample is copied from [ReadmeSampleTests.cs](tests/Maviray.Mapper.Tests/ReadmeSampleTests.cs), a test that runs in every build.

```csharp
public sealed class OrderProfile : MappingProfile
{
    public OrderProfile()
    {
        CreateMap<Order, OrderDto>()
            .ForMember(dto => dto.CustomerName, member => member.MapFrom(order => order.Customer.Name))
            .ForMember(dto => dto.City, member => member.MapFrom(order => order.Customer.Address!.City))
            .ForMember(dto => dto.Currency, member => member.MapFrom((order, context) => context.Items["currency"]))
            .ForMember(dto => dto.InternalNote, member => member.Ignore());

        CreateMap<OrderLine, OrderLineDto>().ReverseMap();

        // OrderSummary is a record: OrderSummary(int Id, string Reference)
        CreateMap<Order, OrderSummary>()
            .ForCtorParam("id", parameter => parameter.MapFrom(order => order.Number))
            .ForCtorParam("reference", parameter => parameter.MapFrom(order => "ORD-" + order.Number));
    }
}
```

```csharp
var configuration = new MappingConfiguration(new OrderProfile());
configuration.AssertConfigurationIsValid();          // throws if a destination member is left unmapped
IObjectMapper mapper = configuration.CreateMapper(); // create it once, at startup

OrderDto dto = mapper.Map<OrderDto>(order, options => options.Items["currency"] = "EUR");
OrderSummary summary = mapper.Map<OrderSummary>(order);
```

For order 42, placed by a customer with no address:
- `dto.City` is `null`;
- `dto.Currency` is `"EUR"`;
- `dto.Lines` holds the mapped lines;
- `summary` is `OrderSummary(42, "ORD-42")`.

To find every profile in an assembly instead, use `MappingConfiguration.FromAssemblies(typeof(OrderProfile).Assembly)`. For a graph nested more than 10 levels deep, set `configuration.MaxDepth`, up to 256, before you call `CreateMapper()`.

## Architecture

The library is the `Maviray.Mapper` assembly. Its public API sits in the root namespace, and the engine behind it is internal. The optional `Maviray.Mapper.DependencyInjection` assembly puts `AddMapper` in Microsoft's namespace, so it appears wherever `IServiceCollection` does.

| Component | Namespace | Responsibility |
| --- | --- | --- |
| Profiles | `Maviray.Mapper` | `MappingProfile` and the fluent `CreateMap`, `ForMember`, `ForCtorParam` and `ForPath` expressions |
| Configuration | `Maviray.Mapper` | `MappingConfiguration`: collects profiles, compiles their maps, validates them, holds the nesting limit and creates the mapper |
| Mapper | `Maviray.Mapper` | `IObjectMapper`, the run-time entry point, with per-call options and `ResolutionContext` |
| Engine | `Maviray.Mapper.Internal` | Type maps, member access through reflection, null-safe rewriting and compiling of `MapFrom` expressions, type conversion and collection mapping |
| Dependency injection | `Microsoft.Extensions.DependencyInjection` | `AddMapper`, in the `Maviray.Mapper.DependencyInjection` package: builds and checks the configuration, and registers it and its mapper as singletons |

## Roadmap

| Version | Delivers |
| --- | --- |
| 0.0.1 | The build and publishing set-up: solution, pull-request build, packages on GitHub Packages |
| 0.1.0 | The mapper, annotated for nullable reference types, with a test for every feature |
| 0.2.0 | Fixes: an empty map to a nullable struct maps as the struct, and exceptions from your own code reach you as thrown. Tests for the documented behaviour that had none. |
| 0.3.0 | A configurable nesting limit, `MaxDepth`, up to 256 levels. The `Maviray.Mapper.DependencyInjection` package. |
| 0.4.0 | Clearer error messages for the nesting limit and `AddMapper`. `AddMapper` refuses a `MappingConfiguration` the application registered itself. |
| 0.4.1 | The `maviray-mapper` Claude Code plugin. Tests that every failed `AddMapper` call leaves the service collection as it was. |
| 0.5.0 | No silent drops: `ForPath` and `ForMember` throw where they can't set a value, instead of dropping it. The plugin says that `ReverseMap`'s map is checked. |
| 0.6.0 | Constructor members and paths: `Ignore` and `Condition` work on members the constructor sets, mapping onto an existing object writes them, and the check reports a parameter with no value. `ForPath` rejects a path that doesn't start at the destination. Messages write types as C# does and say why an object can't be created. |
| Later 0.x releases | API improvements informed by real use. Publishing on nuget.org. |

Later versions have no dates yet.

## Dependency policy

- **The core package ships with nothing else.** `Maviray.Mapper` references no NuGet packages, only the .NET base class library.
- **The dependency-injection package references only Microsoft's DI abstractions.** `Maviray.Mapper.DependencyInjection` depends on `Maviray.Mapper` and `Microsoft.Extensions.DependencyInjection.Abstractions`, and nothing else. With another container, create the mapper with `MappingConfiguration.CreateMapper()` and register it yourself.
- **Reflection and compiled expressions are allowed.** They are how the engine builds its maps, so the library is not trimming or Native AOT safe.
- **Tooling is allowed, because it never ships.** Test projects may use test packages.

## Getting started

The packages target `net10.0`, the current long-term support release of .NET. They are published to GitHub Packages. [Versions and packages](docs/versions-and-packages.md) explains how to add the feed and how versions are calculated. Then:

```bash
dotnet add package Maviray.Mapper --version 0.6.0
```

To register the mapper in Microsoft's dependency injection, add the second package too:

```bash
dotnet add package Maviray.Mapper.DependencyInjection --version 0.6.0
```

```csharp
services.AddMapper(typeof(Program).Assembly);
```

`AddMapper` finds the profiles in the assembly, checks every map, and registers the `MappingConfiguration` and its `IObjectMapper` as singletons, so an invalid map fails while the application starts. Inject `IObjectMapper` where you map. To set `MaxDepth`, or to pass profiles yourself, build the configuration and pass it to `AddMapper` instead. That overload registers it as given, without the check. Either overload throws if an `IObjectMapper` or a `MappingConfiguration` is already registered, so don't register the configuration yourself as well.

To build the solution and run the tests, you need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` pins its version. From the repository root:

```bash
dotnet build
dotnet test
```

## Claude Code skills

The `maviray-mapper` plugin teaches Claude Code to map objects with Maviray.Mapper: profiles, configuration, `IObjectMapper`, the `AddMapper` registration, and the behaviour and errors to expect. It comes from the Maviray marketplace ([Maviray/claude-plugins](https://github.com/Maviray/claude-plugins)). To give your whole team the skill, commit this to your project's `.claude/settings.json`:

```json
{
  "extraKnownMarketplaces": {
    "maviray": { "source": { "source": "github", "repo": "Maviray/claude-plugins" } }
  },
  "enabledPlugins": {
    "maviray-mapper@maviray": true
  }
}
```

Each developer then trusts the folder when Claude Code asks, and installs the plugin once in their clone:

```bash
claude plugin install maviray-mapper@maviray --scope project
```

To install it for yourself only, in every project:

```bash
claude plugin marketplace add Maviray/claude-plugins
claude plugin install maviray-mapper@maviray
```

The skill follows this repository's `main` branch, which matches the latest released package. `claude plugin update maviray-mapper@maviray` picks up a newer version. The skill sources are in [plugins/maviray-mapper](plugins/maviray-mapper).

## Repository layout

| Path | Contents |
| --- | --- |
| `src/Maviray.Mapper/` | The library |
| `src/Maviray.Mapper.DependencyInjection/` | The dependency-injection package |
| `tests/Maviray.Mapper.Tests/` | Tests of the library |
| `tests/Maviray.Mapper.DependencyInjection.Tests/` | Tests of the dependency-injection package |
| `plugins/maviray-mapper/` | The Claude Code plugin and its skill |
| `docs/` | How versions and packages work, and each release's specs, plans and execution logs |
| `.github/workflows/` | The build check for pull requests, and package publishing |
| `GitVersion.yml` | The version rules |
| `global.json`, `nuget.config`, `Directory.Packages.props` | The SDK version, the package source and the package versions |
| `CONTRIBUTING.md` | How to report issues and contribute |
| `LICENSE` | MIT License |
| `.gitattributes`, `.gitignore` | Line endings and ignored files |

## Contributing

Issues and pull requests are welcome. Pull requests target `develop`, and every merge into `develop` or `main` needs the maintainer's approval.

Read [CONTRIBUTING.md](CONTRIBUTING.md) before you start.

## Licence

Maviray.Mapper is licensed under the [MIT License](LICENSE).
