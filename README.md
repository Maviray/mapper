# Maviray.Mapper

An in-memory object mapper for .NET. You declare maps in profiles with a fluent API that will feel familiar to AutoMapper users, and the mapper copies values between objects: entities to DTOs and back, records and other immutable types, nested objects and collections. It uses only the .NET base class library.

> **Status: early development.** Version 0.0.1 contains only the build and publishing set-up: the `Maviray.Mapper` package exists but has no features yet. The next milestone, 0.1.0, delivers the mapper described below, with its test suite.

## Why

- **No third-party dependency.** The package uses only the .NET base class library, so no mapping package or its licence terms reach your domain or application code.
- **A familiar API.** Profiles, `CreateMap`, `ForMember` and `ReverseMap` have the shape many .NET teams already know.
- **Fails fast.** `AssertConfigurationIsValid()` checks every map at startup. A reference cycle stops with a catchable `MappingRecursionException` instead of a stack overflow that ends the process.
- **Small and MIT licensed.** One assembly with a deliberately small API surface.

## What it covers

Planned for 0.1.0:

- **Profiles.** Derive from `MappingProfile` and declare maps with `CreateMap<TSource, TDestination>()`. Profiles are found by scanning assemblies, or passed in directly.
- **Member configuration.** `ForMember` with `MapFrom`, `Ignore` and `Condition`. `MapFrom` expressions are null-safe: `src => src.Address.City` yields `null` when `Address` is `null`.
- **Records and immutable types.** Constructor parameters are matched by name, `ForCtorParam` maps the ones that don't match, and `ConstructUsing` takes over construction entirely.
- **Nested destinations.** `ForPath` maps into `dest => dest.Shipping.City` and creates the intermediate objects on demand.
- **Reverse and custom maps.** `ReverseMap` creates the opposite map by convention. `ConvertUsing` replaces member-by-member mapping with your own function.
- **Convention maps.** Pairs you never declared but whose members match by name are mapped on demand, and the map is cached.
- **Collections and object graphs.** Lists, arrays and nested objects are mapped recursively.
- **Per-call context.** Values passed in `Items` for one `Map` call reach context-aware resolvers anywhere in the graph.
- **Mapping onto an existing instance,** and a non-generic `Map` for types known only at run time.

**Not in scope:**

- `IQueryable` projection (`ProjectTo`) or any translation to SQL. The mapper works on objects in memory.
- Cyclic object graphs. The mapper detects them and throws `MappingRecursionException`.
- Trimming and Native AOT. The engine builds its maps with reflection and compiled expressions.

## Planned API

This is the shape of the 0.1.0 API. Names and details may change before then.

```csharp
public sealed class OrderProfile : MappingProfile
{
    public OrderProfile()
    {
        CreateMap<Order, OrderDto>()
            .ForMember(dto => dto.CustomerName, member => member.MapFrom(order => order.Customer.Name))
            .ForMember(dto => dto.InternalNote, member => member.Ignore());

        CreateMap<OrderLine, OrderLineDto>().ReverseMap();

        // OrderSummary is a record: OrderSummary(int Id, string Reference)
        CreateMap<Order, OrderSummary>()
            .ForCtorParam("reference", parameter => parameter.MapFrom(order => "ORD-" + order.Number));
    }
}

var configuration = MappingConfiguration.FromAssemblies(typeof(OrderProfile).Assembly);
configuration.AssertConfigurationIsValid();          // throws at startup if a member is left unmapped
IObjectMapper mapper = configuration.CreateMapper(); // create once; register it as a singleton

OrderDto dto = mapper.Map<OrderDto>(order);
OrderDto priced = mapper.Map<OrderDto>(order, options => options.Items["currency"] = "EUR");
```

## Architecture

The library is one assembly, `Maviray.Mapper`. The public API sits in the root namespace, and the engine behind it is internal.

| Component | Namespace | Responsibility |
| --- | --- | --- |
| Profiles | `Maviray.Mapper` | `MappingProfile` and the fluent `CreateMap`, `ForMember`, `ForCtorParam` and `ForPath` expressions |
| Configuration | `Maviray.Mapper` | `MappingConfiguration`: collects profiles, compiles their maps, validates them and creates the mapper |
| Mapper | `Maviray.Mapper` | `IObjectMapper`, the run-time entry point, with per-call options and `ResolutionContext` |
| Engine | `Maviray.Mapper.Internal` | Type maps, compiled member access, null-safe expression rewriting, type conversion and collection mapping |

## Roadmap

| Version | Delivers |
| --- | --- |
| 0.0.1 | The build and publishing set-up: solution, pull-request build, packages on GitHub Packages |
| 0.1.0 | The mapper and its test suite |

Versions have no dates yet.

## Dependency policy

- **The package ships with nothing else.** It references no NuGet packages, only the .NET base class library.
- **No dependency-injection package.** Create the mapper with `MappingConfiguration.CreateMapper()` and register it in your container yourself.
- **Reflection and compiled expressions are allowed.** They are how the engine builds its maps, so the library is not trimming or Native AOT safe.
- **Tooling is allowed, because it never ships.** Test projects may use test packages.

## Getting started

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The library targets `net10.0`, the current long-term support release, and `global.json` pins the SDK version.

To build the solution and run the tests, from the repository root:

```bash
dotnet build
dotnet test
```

Packages are published to GitHub Packages. [Versions and packages](docs/versions-and-packages.md) explains how to add the feed and how versions are calculated.

## Repository layout

| Path | Contents |
| --- | --- |
| `src/Maviray.Mapper/` | The library |
| `tests/Maviray.Mapper.Tests/` | Its tests |
| `docs/` | How versions and packages work |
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
