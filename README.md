# Maviray.Mapper

An in-memory object mapper for .NET. You declare maps in profiles with a fluent API that will feel familiar to AutoMapper users, and the mapper copies values between objects: entities to DTOs and back, records and other immutable types, nested objects and collections. It uses only the .NET base class library.

> **Status: 0.2.0.** It has the mapper described below, annotated for nullable reference types, with a test for every feature. 0.2.0 fixes two defects found after 0.1.0: an empty map to a nullable struct gave default values, and exceptions from your own code arrived wrapped. Before 1.0, a minor release may still change the public API.

## Why

- **No third-party dependency.** The package uses only the .NET base class library, so no mapping package or its licence terms reach your domain or application code.
- **A familiar API.** Profiles, `CreateMap`, `ForMember` and `ReverseMap` have the shape many .NET teams already know.
- **Honest about null.** The API is annotated for nullable reference types. Map a non-null object and you get a non-null result, with no `!` and no null check.
- **Fails fast and plainly.**
  - `AssertConfigurationIsValid()` checks every map at startup.
  - A reference cycle stops with a catchable `MappingRecursionException`, not a stack overflow that ends the process.
  - An exception thrown by your own code, such as a constructor that validates its arguments, reaches you as thrown. It isn't wrapped in a `TargetInvocationException`.
- **Small and MIT licensed.** One assembly with a deliberately small API surface.

## What it covers

- **Profiles.** Derive from `MappingProfile`, and declare maps with `CreateMap<TSource, TDestination>()`. Profiles are found by scanning assemblies, or passed in directly.
- **Member configuration.** `ForMember` with `MapFrom`, `Ignore` and `Condition`.
  - `MapFrom` expressions are null-safe. With a `null` `Address`, `src => src.Address!.City` gives `null` instead of throwing.
  - Write `!` after a nullable member, as here. An expression tree can't hold `?.`, and the mapper guards the chain anyway.
  - An explicit fallback still applies: `src => src.Address!.City ?? "n/a"` gives `"n/a"`.
- **Records and immutable types.**
  - Constructor parameters are matched by name.
  - `ForCtorParam` maps the parameters that don't match.
  - `ConstructUsing` takes over construction entirely.
- **Nested destinations.** `ForPath` maps into `dest => dest.Shipping.City`, and creates the intermediate objects on demand.
- **Reverse and custom maps.** `ReverseMap` creates the opposite map by convention. `ConvertUsing` replaces member-by-member mapping with your own function.
- **Convention maps.** Pairs you never declared, but whose members match by name, are mapped on demand, and the map is cached.
- **Collections and object graphs.**
  - Lists, arrays and nested objects are mapped recursively.
  - A nullable struct, such as `PointDto?`, maps as its struct does. An empty `CreateMap<Point, PointDto?>()` changes nothing. Configure it, for example with `ConvertUsing`, to map the nullable struct its own way.
- **Maps for base types.** A map declared for a base class or an interface is used for derived types.
- **Value conversions.**
  - Between nullable and non-nullable values, and between convertible types such as `int` and `long`.
  - Enums from numbers, and from text, ignoring case.
  - `Guid` from text.
  - Simple values (numbers, dates, enums and `Guid`) to text, in the invariant culture.
- **Per-call context.** Values passed in `Items` for one `Map` call reach context-aware resolvers anywhere in the graph.
- **Mapping onto an existing instance.** Members are overwritten, and an existing list is cleared and filled. Every element is mapped first, so an element that fails to map leaves the list as it was. A non-generic `Map` handles types known only at run time.

**Not in scope:**

- `IQueryable` projection (`ProjectTo`) or any translation to SQL. The mapper works on objects in memory.
- Cyclic object graphs, and graphs nested more than 10 levels deep. The mapper stops with `MappingRecursionException`.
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

To find every profile in an assembly instead, use `MappingConfiguration.FromAssemblies(typeof(OrderProfile).Assembly)`.

## Architecture

The library is one assembly, `Maviray.Mapper`. The public API sits in the root namespace, and the engine behind it is internal.

| Component | Namespace | Responsibility |
| --- | --- | --- |
| Profiles | `Maviray.Mapper` | `MappingProfile` and the fluent `CreateMap`, `ForMember`, `ForCtorParam` and `ForPath` expressions |
| Configuration | `Maviray.Mapper` | `MappingConfiguration`: collects profiles, compiles their maps, validates them and creates the mapper |
| Mapper | `Maviray.Mapper` | `IObjectMapper`, the run-time entry point, with per-call options and `ResolutionContext` |
| Engine | `Maviray.Mapper.Internal` | Type maps, member access through reflection, null-safe rewriting and compiling of `MapFrom` expressions, type conversion and collection mapping |

## Roadmap

| Version | Delivers |
| --- | --- |
| 0.0.1 | The build and publishing set-up: solution, pull-request build, packages on GitHub Packages |
| 0.1.0 | The mapper, annotated for nullable reference types, with a test for every feature |
| 0.2.0 | Fixes: an empty map to a nullable struct maps as the struct, and exceptions from your own code reach you as thrown. Tests for the documented behaviour that had none. |
| Later 0.x releases | API improvements informed by real use, such as a dependency-injection package and a configurable nesting limit. Publishing on nuget.org. |

Later versions have no dates yet.

## Dependency policy

- **The package ships with nothing else.** It references no NuGet packages, only the .NET base class library.
- **No dependency-injection package.** Create the mapper with `MappingConfiguration.CreateMapper()`, and register it in your container yourself.
- **Reflection and compiled expressions are allowed.** They are how the engine builds its maps, so the library is not trimming or Native AOT safe.
- **Tooling is allowed, because it never ships.** Test projects may use test packages.

## Getting started

The package targets `net10.0`, the current long-term support release of .NET. It is published to GitHub Packages. [Versions and packages](docs/versions-and-packages.md) explains how to add the feed and how versions are calculated. Then:

```bash
dotnet add package Maviray.Mapper --version 0.2.0
```

To build the solution and run the tests, you need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). `global.json` pins its version. From the repository root:

```bash
dotnet build
dotnet test
```

## Repository layout

| Path | Contents |
| --- | --- |
| `src/Maviray.Mapper/` | The library |
| `tests/Maviray.Mapper.Tests/` | Its tests |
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
