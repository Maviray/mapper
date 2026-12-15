# The public API

Every public type is in the namespace `Maviray.Mapper`, except `MapperServiceCollectionExtensions`, which is in
`Microsoft.Extensions.DependencyInjection`. The engine behind them is internal.

## `MappingProfile`

An abstract class. Derive from it, and declare maps in the constructor.

| Member | What it does |
| --- | --- |
| `protected IMappingExpression<TSource, TDestination> CreateMap<TSource, TDestination>()` | Declares a map, and returns its expression for configuration |

A profile with a public parameterless constructor is found by `MappingConfiguration.FromAssemblies` and `AddMapper`.
Abstract and open generic profiles are skipped. So is a profile whose constructors all take arguments: create it
yourself and pass it to the `MappingConfiguration` constructor.

## `IMappingExpression<TSource, TDestination>`

Every method returns the expression, so calls chain.

| Member | What it does |
| --- | --- |
| `ForMember<TMember>(Expression<Func<TDestination, TMember>> destinationMember, Action<IMemberConfigurationExpression<TSource, TDestination, TMember>> memberOptions)` | Configures one member of the destination itself. A nested member, such as `dto => dto.Shipping.City`, throws `ArgumentException`: use `ForPath`. From 0.5.0, `AssertConfigurationIsValid` reports a member the map can neither set nor pass to the constructor it uses, such as a get-only property that isn't a parameter of that constructor, a field, or a setter private to a base class. From 0.6.0, options that call neither `MapFrom` nor `Ignore`, such as a `Condition` alone, on a member the source doesn't have are reported as giving no value. On a `ForPath` root, put the `Condition` on the `ForPath` |
| `ForCtorParam(string ctorParamName, Action<ICtorParamConfigurationExpression<TSource>> paramOptions)` | Configures a parameter of the destination's constructor, by name, ignoring case. Its options must call `MapFrom`, or it throws `ArgumentException` (from 0.6.0). It wins over a `ForMember` for the same member, and `AssertConfigurationIsValid` reports the pair (from 0.6.0) |
| `ForPath<TMember>(Expression<Func<TDestination, TMember>> destinationPath, Action<IPathConfigurationExpression<TSource, TDestination, TMember>> pathOptions)` | Configures a nested destination member. An object on the path that is `null` is created when its property has a setter and its type is a class that isn't abstract and has a public parameterless constructor. Otherwise `Map` throws `InvalidOperationException` (from 0.5.0; before, the path was skipped silently). From 0.5.0, it throws `ArgumentException` when it is declared for a leaf with no setter, a leaf inside a struct, or options without `MapFrom` or `Ignore`. From 0.6.0, the path must be a chain of properties starting at the destination, which may be cast to an interface it implements or a base class; a cast inside the path, a method call, an indexer, a field, a static property or a captured variable throws `ArgumentException` when it is declared. See behaviour.md |
| `ReverseMap()` | Declares the opposite map, by convention, and returns it as `IMappingExpression<TDestination, TSource>`. The configuration of this map isn't reversed |
| `ConvertUsing(Func<TSource, TDestination> converter)` | Converts the whole pair with your function, instead of member by member. Return a non-null object for a non-null source |
| `ConstructUsing(Func<TSource, TDestination> factory)` | Creates the destination with your factory. Its members are then mapped as usual. Return a non-null object |

## `IMemberConfigurationExpression<TSource, TDestination, TMember>` (used in `ForMember`)

| Member | What it does |
| --- | --- |
| `MapFrom<TSourceMember>(Expression<Func<TSource, TSourceMember>> sourceMember)` | Takes the value from an expression over the source. Member chains are null-safe (see behaviour.md) |
| `MapFrom(Func<TSource, object?> resolver)` | Takes the value from a function of the source |
| `MapFrom(Func<TSource, ResolutionContext, object?> resolver)` | Takes the value from a function of the source and the per-call context |
| `Ignore()` | Leaves the member out. It keeps the value the destination gives it. For a member the constructor sets, the parameter gets its declared default, else the default of its type (from 0.6.0) |
| `Condition(Func<TSource, bool> predicate)` | Maps the member only when the predicate is `true`. Otherwise the member keeps its value. For a member the constructor sets, it runs before the constructor, and `false` passes the parameter's default (from 0.6.0) |

## `ICtorParamConfigurationExpression<TSource>` (used in `ForCtorParam`)

The three `MapFrom` overloads of `IMemberConfigurationExpression`. There is no `Ignore` or `Condition`: put them on a
`ForMember` for the parameter's member instead (from 0.6.0).

## `IPathConfigurationExpression<TSource, TDestination, TMember>` (used in `ForPath`)

The same members as `IMemberConfigurationExpression`: the three `MapFrom` overloads, `Ignore` and `Condition`.

## `MappingConfiguration`

A sealed class: the compiled maps of a set of profiles.

| Member | What it does |
| --- | --- |
| `MappingConfiguration(params MappingProfile[] profiles)` | Builds the configuration from these profiles. `null` profiles are skipped |
| `MappingConfiguration(IEnumerable<MappingProfile> profiles)` | The same, from a sequence |
| `static MappingConfiguration FromAssemblies(params Assembly[] assemblies)` | Creates every profile it finds in the assemblies (see `MappingProfile`), and builds the configuration. `null` assemblies are skipped. An exception from a profile's constructor reaches the caller as thrown (from 0.2.0) |
| `static MappingConfiguration FromProfileCollection(IEnumerable<MappingProfile> profiles)` | The same as the constructor |
| `int MaxDepth { get; set; }` | How many levels of nested objects a mapper maps before it throws `MappingRecursionException`. The default is 10, and the range is 1 to 256; another value throws `ArgumentOutOfRangeException` (from 0.3.0) |
| `IObjectMapper CreateMapper()` | Creates a mapper with the current `MaxDepth`. A mapper keeps the limit it was created with |
| `void AssertConfigurationIsValid()` | Throws `InvalidOperationException` ("Mapping configuration is invalid: …") when a declared map leaves a destination member unmapped, when a `ForCtorParam` names a parameter the constructor doesn't have, or (from 0.5.0) when a `ForMember` names a member the map can't set. From 0.6.0, also when a `ForMember` and a `ForCtorParam` configure one member, when a parameter of the constructor the map uses gets no value, or when a `ForMember` gives no value. A pair with `ConvertUsing` isn't checked for members. Convention maps, which are never declared, aren't checked |

## `IObjectMapper`

Thread-safe. For a `null` source, the overloads that create an object return `null` (or `default`), and the ones that
map onto an existing object return it unchanged. The compiler knows that a non-null source gives a non-null result.

| Member | What it does |
| --- | --- |
| `TDestination? Map<TDestination>(object? source)` | Maps to a new `TDestination` |
| `TDestination? Map<TDestination>(object? source, Action<IMappingOperationOptions> configureOptions)` | The same, with per-call `Items` |
| `TDestination? Map<TSource, TDestination>(TSource source)` | Maps to a new `TDestination` |
| `TDestination? Map<TSource, TDestination>(TSource source, Action<IMappingOperationOptions> configureOptions)` | The same, with per-call `Items` |
| `TDestination? Map<TSource, TDestination>(TSource source, TDestination destination)` | Maps onto an existing object and returns it (see behaviour.md) |
| `TDestination? Map<TSource, TDestination>(TSource source, TDestination destination, Action<IMappingOperationOptions> configureOptions)` | The same, with per-call `Items` |
| `object? Map(object? source, Type sourceType, Type destinationType)` | Maps when the types are known only at run time |

## `IMappingOperationOptions` and `ResolutionContext`

| Member | What it does |
| --- | --- |
| `IMappingOperationOptions.Items` | `IDictionary<string, object?>`: values for one `Map` call, set in `configureOptions` |
| `ResolutionContext.Items` | The same values, read in a context-aware `MapFrom`. One context flows through the whole graph of a call, nested members and collection elements included |

## `MappingRecursionException`

A sealed `InvalidOperationException`, thrown for a reference cycle or a graph nested deeper than `MaxDepth`. Its
properties are `SourceType`, `DestinationType` and `MaxDepth`, all read-only.

## `MapperServiceCollectionExtensions` (package `Maviray.Mapper.DependencyInjection`, from 0.3.0)

| Member | What it does |
| --- | --- |
| `IServiceCollection AddMapper(this IServiceCollection services, params Assembly[] assemblies)` | Finds the profiles, checks the configuration, and registers it and its mapper as singletons |
| `IServiceCollection AddMapper(this IServiceCollection services, MappingConfiguration configuration)` | Registers a configuration you built, as given, and its mapper |

The rules of both are in [dependency-injection.md](dependency-injection.md).
