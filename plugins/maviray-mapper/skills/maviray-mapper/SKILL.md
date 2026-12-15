---
name: maviray-mapper
description: >-
  Use when writing, reviewing or debugging code that maps one object to another in a .NET project that references
  Maviray.Mapper or Maviray.Mapper.DependencyInjection: entities to DTOs or view models, records, nested objects,
  collections, or code there that uses MappingProfile, MappingConfiguration, IObjectMapper, CreateMap, ForMember,
  ForCtorParam, ForPath or AddMapper. Also use when moving mapping code from AutoMapper to Maviray.Mapper, when
  adding these packages to a project, or when MappingRecursionException, "Mapping configuration is invalid" or an
  InvalidOperationException from AddMapper appears.
---

# Maviray.Mapper

## Overview

Maviray.Mapper maps objects in memory. You declare maps in profiles with a fluent API that looks like AutoMapper's,
and `IObjectMapper` copies the values. The names and the features differ from AutoMapper's, so use only the API in
this skill and its references.

- **The source isn't on disk** in a consuming project. The package's README and XML docs are in the NuGet cache.
- **The installed version** is in the project's `.csproj`, or in `Directory.Packages.props` with central package
  management. A feature marked "(from 0.x)" needs that version or later.
- **The namespaces:** `Maviray.Mapper` for the mapper, and `Microsoft.Extensions.DependencyInjection` for `AddMapper`.
- **Only for Maviray.Mapper.** In a project that uses AutoMapper and not Maviray.Mapper, this skill doesn't apply.

## The standard set-up

**0. Install.** The packages are on Maviray's GitHub Packages feed, not on nuget.org, and restoring them needs a
GitHub token with the `read:packages` scope. See [references/installing.md](references/installing.md).

**1. Declare the maps in a profile.**

```csharp
public sealed class OrderProfile : MappingProfile
{
    public OrderProfile()
    {
        CreateMap<Order, OrderDto>()
            .ForMember(dto => dto.CustomerName, member => member.MapFrom(order => order.Customer.Name))
            .ForMember(dto => dto.Placed, member => member.MapFrom(order => order.PlacedOn))
            .ForMember(dto => dto.InternalNote, member => member.Ignore());
    }
}
```

- **Members with the same name map by convention,** ignoring case. Everything else needs `ForMember`. The mapper
  doesn't flatten: `CustomerName` isn't filled from `Customer.Name` by itself.
- **Every destination member must be accounted for:** mapped, ignored, or set through the constructor.
  `AssertConfigurationIsValid()` throws and lists the members that aren't.

**2. Register it.**

With Microsoft's dependency injection, through the `Maviray.Mapper.DependencyInjection` package (from 0.3.0):

```csharp
services.AddMapper(typeof(OrderProfile).Assembly);
```

`AddMapper` finds every profile in the assembly, checks every map while the application starts, and registers the
`MappingConfiguration` and its `IObjectMapper` as singletons. Its rules are in
[references/dependency-injection.md](references/dependency-injection.md).

Without dependency injection, for example in a console tool or a test:

```csharp
var configuration = new MappingConfiguration(new OrderProfile());
configuration.AssertConfigurationIsValid();
IObjectMapper mapper = configuration.CreateMapper();
```

**3. Map.** Inject `IObjectMapper`. It is thread-safe: create it once, at startup.

```csharp
public sealed class OrderQueries(ShopContext db, IObjectMapper mapper)
{
    public List<OrderDto> PlacedIn(int year)
    {
        // The mapper works on objects in memory: filter in the query, load, then map.
        var orders = db.Orders
            .Include(order => order.Customer)
            .Where(order => order.PlacedOn.Year == year)
            .ToList();

        return mapper.Map<List<OrderDto>>(orders);
    }
}
```

## Coming from AutoMapper

| AutoMapper | Maviray.Mapper |
| --- | --- |
| `Profile` | `MappingProfile` |
| `IMapper` | `IObjectMapper` |
| `MapperConfiguration` | `MappingConfiguration` |
| `cfg.AddProfile<T>()`, `cfg.AddMaps(assembly)` | `new MappingConfiguration(new T())`, `MappingConfiguration.FromAssemblies(assembly)` |
| `services.AddAutoMapper(assembly)` | `services.AddMapper(assembly)` (from 0.3.0) |
| `ForMember`, `MapFrom`, `Ignore`, `Condition`, `ForPath`, `ForCtorParam`, `ConvertUsing`, `ConstructUsing`, `AssertConfigurationIsValid` | The same names |
| `ReverseMap` | The same name, but the reverse map is checked like any other. Ignore or map the members it can't fill on the expression `ReverseMap()` returns (see `references/behaviour.md`) |

**Not available:**
- `ProjectTo`, or any other `IQueryable` projection;
- flattening, such as `CustomerName` from `Customer.Name`;
- `PreserveReferences`, and `MaxDepth` on a single map. `MaxDepth` is set once, on the configuration;
- resolver and converter classes such as `IValueResolver` and `ITypeConverter`. Use the delegates of `MapFrom` and
  `ConvertUsing`;
- `ForAllMembers`, `BeforeMap`, `AfterMap`;
- `Include`, and polymorphic destinations. A map for a base type is used for a derived source, but it builds the
  base destination: `Map<AnimalDto>(dog)` gives an `AnimalDto` even when a `Dog` to `DogDto` map exists. Map to the
  derived DTO type explicitly, such as `Map<DogDto>(dog)`.

## Common mistakes

| Mistake | What happens | Fix |
| --- | --- | --- |
| `?.` inside `MapFrom` | Compile error CS8072: an expression tree can't hold `?.` | Write `!`: `order => order.Customer.Address!.City`. The mapper makes the chain null-safe, and `?? "unknown"` still applies |
| Expecting `CustomerName` from `Customer.Name` | It stays at its default, and the check lists it as unmapped | `ForMember(dto => dto.CustomerName, member => member.MapFrom(order => order.Customer.Name))` |
| `ForMember(dto => dto.Shipping.City, …)` | `ArgumentException` while the configuration is built | A map for the nested type, or `ForPath` when that type is a class with a public parameterless constructor or the destination creates it. See [references/behaviour.md](references/behaviour.md) |
| `ForPath(dto => dto.Shipping.City, …)` where `Shipping` is `null` and get-only, or `null` and of a type without a public parameterless constructor, such as a positional record | `InvalidOperationException` while mapping (from 0.5.0). `AssertConfigurationIsValid` passes. Before 0.5.0 the value was dropped silently | Map the nested type: `CreateMap<Address, ShippingDto>()` and `ForMember(dto => dto.Shipping, member => member.MapFrom(order => order.Customer.Address))`. Or create `Shipping` in the destination's constructor |
| `ForMember` on a get-only property that isn't a parameter of the constructor the map uses, as when the class also has a parameterless constructor, a field, or a setter private to a base class | The check reports "ForMember names members the map can't set" (from 0.5.0). Before 0.5.0 the value was dropped silently | Give the property a setter, or set it through the constructor with `ForCtorParam` instead of `ForMember` |
| `ForMember(dto => dto.Shipping, member => member.Condition(…))` on a member that a `ForPath` fills | The check reports "ForMember gives no value for [Shipping]" (from 0.6.0). Before 0.6.0 it reported "ForMember names members the map can't set" | Put the `Condition` on the `ForPath`: `.ForPath(dto => dto.Shipping.City, path => { path.Condition(…); path.MapFrom(…); })` |
| `ForMember` and `ForCtorParam` for the same member | The `ForCtorParam` value is used, and the check reports "ForMember and ForCtorParam both configure [City]" (from 0.6.0). Before 0.6.0 the `ForMember` was dropped silently | Keep one of the two |
| A record parameter with no source member, such as `Email` | The check reports "constructor parameters with no value [Email]" (from 0.6.0). Before 0.6.0 the parameter got its type's default silently | `ForCtorParam("email", …)`, `ForMember(card => card.Email, member => member.Ignore())` to pass the default, or a declared default |
| Raising `MaxDepth` for a parent/child graph | Still `MappingRecursionException`: a cycle throws at any depth | Ignore the back-reference, or map to a DTO without it |
| `ProjectTo`, or expecting a query to be translated | `ProjectTo` doesn't exist. Mapping an `IQueryable` runs it and loads whole entities, and a navigation that isn't `Include`d is `null` | Filter in the query, `Include` what the map reads, call `ToList()`, then `Map<List<TDto>>` |
| Registering `MappingConfiguration` yourself, then calling `AddMapper` | `InvalidOperationException` (from 0.4.0) | Pass that configuration to `services.AddMapper(configuration)` |
| Calling `AddMapper` twice, or registering `IObjectMapper` yourself as well | `InvalidOperationException` | Call `AddMapper` once |
| Declaring the same pair in two profiles | Only the last declaration is used, and with assembly scanning which one is last isn't defined. The check validates both | Declare each pair once |
| `services.AddMapper(configuration)` without a check | An unmapped member silently keeps its default value | Call `configuration.AssertConfigurationIsValid()` first |
| A new configuration or mapper per call | A new configuration compiles every map again, and a new mapper loses its cached convention maps | Create both once |

## Reference files

- **[references/api.md](references/api.md):** every public type and member. Read it for a member's exact signature.
- **[references/behaviour.md](references/behaviour.md):** conventions, nulls, records, nested destinations,
  collections, mapping onto an existing object, conversions, cycles and `MaxDepth`, and the exceptions. Read it
  before relying on a behaviour this page doesn't show.
- **[references/dependency-injection.md](references/dependency-injection.md):** both `AddMapper` overloads and their
  rules.
- **[references/installing.md](references/installing.md):** adding the packages and the feed, on a developer machine
  and on CI.
