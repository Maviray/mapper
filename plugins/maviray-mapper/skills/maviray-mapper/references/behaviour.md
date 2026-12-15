# Behaviour

How the mapper behaves, with a sample for each case that needs configuration. The samples use these types:
- `Order { Id, PlacedOn, Customer, Lines, InternalNote }`;
- `Customer { Id, Name, Address? }`;
- `Address { Street, City }`;
- `OrderLine { Order, Product, Quantity }`, where each line points back to its order.

## Conventions

- **Same name, any case.** A public destination property with a setter, even a private or `init` one, takes the
  source property with the same name, ignoring case. A setter that is private to a base class isn't seen, so that
  property isn't set, as with an entity's `Id { get; private set; }` declared on its base class.
- **No flattening.** `CustomerName` isn't filled from `Customer.Name`. Use `ForMember` with `MapFrom`.
- **Unconfigured pairs map by convention.** A pair you never declared, such as a nested object or a collection's
  element, is mapped by member names, and its map is cached. `AssertConfigurationIsValid` checks only declared maps.
- **Base types.** A map declared for a base class or an interface is used for a derived source. An EF Core
  lazy-loading proxy maps with its entity's map.
- **No polymorphic destination.** The base map builds the base destination: `Map<AnimalDto>(dog)` gives an
  `AnimalDto`, even when a `Dog` to `DogDto` map exists, and so does each element of a `List<AnimalDto>`. Map to the
  derived DTO type explicitly when you need its members.
- **A pair declared twice.** Only the last declaration is used, and `AssertConfigurationIsValid` checks both. With
  assembly scanning, which declaration is last isn't defined, so declare each pair once.

## Null-safe `MapFrom`

A member chain in a `MapFrom` expression is null-safe: when a link is `null`, the result is `null` instead of a
`NullReferenceException`. Write `!` after a nullable member, because an expression tree can't hold `?.`.

```csharp
public sealed class OrderCityProfile : MappingProfile
{
    public OrderCityProfile()
    {
        // Customer.Address is nullable: write ! because an expression tree can't hold ?.
        // The mapper makes the chain null-safe, so a missing address gives null, and ?? supplies the fallback.
        CreateMap<Order, OrderCityDto>()
            .ForMember(dto => dto.City, member => member.MapFrom(order => order.Customer.Address!.City ?? "unknown"));
    }
}
```

- **An explicit fallback still applies.** Each branch of a conditional, each operand of `??`, and the right operand of
  `&&` and `||` guard their own chains. So `?? "unknown"` gives `"unknown"`.
- **Inside a nested lambda,** such as `order => order.Lines.Select(line => line.Product)`, each lambda guards its own
  chains.
- **The delegate overloads aren't rewritten.** `MapFrom(Func<…>)` runs your function as written.

## Records and constructors

Constructor parameters are matched by name, ignoring case. `ForCtorParam` maps the ones that don't match, and
`ConstructUsing` takes over construction.

```csharp
public sealed class OrderSummaryProfile : MappingProfile
{
    public OrderSummaryProfile()
    {
        // OrderSummary is a record: OrderSummary(int OrderNumber, string Customer)
        CreateMap<Order, OrderSummary>()
            .ForCtorParam("orderNumber", parameter => parameter.MapFrom(order => order.Id))
            .ForCtorParam("customer", parameter => parameter.MapFrom(order => order.Customer.Name));
    }
}
```

**`ForMember` on a member the constructor sets (from 0.6.0).** The map passes the member's value to the parameter of
the same name, so `MapFrom`, `Ignore` and `Condition` work as they do for a member with a setter:
- **`Ignore`** passes the parameter's declared default, else the default of its type, never the source member of the
  same name. Before 0.6.0 the source member was passed anyway.
- **`Condition`** runs before the constructor. When it is `false`, the parameter gets its default and the value isn't
  computed. Before 0.6.0 the condition was ignored.
- **`ForCtorParam` for the same member** wins while mapping, and `AssertConfigurationIsValid` reports the pair:
  "Address -> CityCard: ForMember and ForCtorParam both configure [City]". Keep one of the two.
- **`ForCtorParam` needs `MapFrom`.** Options without it throw `ArgumentException` when they are declared: "ForCtorParam
  'city' needs MapFrom."

Which constructor the map uses doesn't change: a parameterless one is preferred unless the map has a `ForCtorParam`.

**A parameter that gets no value is reported (from 0.6.0).** A parameter of the constructor the map uses, with no
`ForCtorParam`, no `ForMember` with `MapFrom` or `Ignore`, no `ForPath` that fills its member, no source member of the
same name and no declared default, is reported by `AssertConfigurationIsValid`, as an unmapped member with a setter is:
"Customer -> CustomerCard: constructor parameters with no value [Email]". The fixes are a source member,
`ForCtorParam`, `Ignore` on its member, which passes its default, or a declared default. A parameter of a nullable
type is reported too. Without the check, it gets the default of its type, as before.

## Nested destinations

`ForMember` takes only a member of the destination itself. For `dto.Shipping.City`, use `ForPath`, or a map for the
nested type.

```csharp
public sealed class OrderShippingProfile : MappingProfile
{
    public OrderShippingProfile()
    {
        // ForPath fills a member of a nested destination, and creates Shipping when it is null.
        CreateMap<Order, OrderShippingDto>()
            .ForPath(dto => dto.Shipping!.Street, path => path.MapFrom(order => order.Customer.Address!.Street))
            .ForPath(dto => dto.Shipping!.City, path => path.MapFrom(order => order.Customer.Address!.City));
    }
}
```

**When `ForPath` creates the nested object.** It creates `Shipping` when it is `null`, if `Shipping` has a setter
and its type is a class that isn't abstract and has a public parameterless constructor. With a missing source,
`Shipping` is still created, with `null` members, even if they are declared as non-nullable strings. A nested object
that isn't `null`, such as `public ShippingDto Shipping { get; } = new();`, is filled as it is.

**When `ForPath` fails (from 0.5.0).** Before 0.5.0, each of these dropped the value without an error, except where
noted:
- **When it is declared,** `ForPath` throws `ArgumentException` for:
  - a path that isn't a chain of properties starting at the destination (from 0.6.0; before, a cast or a method call in
    the path was accepted and failed while mapping with `TargetException`). A cast inside the path, a method call, an
    indexer, a field, a static property or a captured variable is rejected: "ForPath 'dto => Convert(dto.Extra,
    ShippingDto).City' must be a chain of properties starting at the destination, such as d => d.Shipping.City." A
    cast of the destination itself to an interface it implements or a base class is accepted, as a generic helper
    constrained to an interface writes `dto => dto.Shipping.City`;
  - a leaf with no setter, such as `public string City => "";`;
  - a leaf inside a struct, such as `dto => dto.Shipping.City` where `Shipping` is a struct, because the value would
    be set on a copy;
  - options that call neither `MapFrom` nor `Ignore`, such as only a `Condition`.
- **While mapping,** `Map` throws `InvalidOperationException` when `Shipping` is `null` and the mapper can't create
  and keep it: it has no setter, it sits inside a copy of a struct, or its type is an interface, abstract, a nullable
  struct, or a type without a public parameterless constructor, such as a positional record. The message names the
  property, the reason (from 0.6.0) and the fix, for example: "Can't map Order to OrderShippingRecordDto: ForPath
  'dto => dto.Shipping.Street' needs Shipping, which is null, and the mapper can't create ShippingRecord: it has no
  public parameterless constructor. Map Shipping with ForMember and a map for ShippingRecord instead." For an object
  further down the path, such as `Address` in `dto => dto.Delivery.Address.City`, the fix names `ForPath` and its
  path, "Map Delivery.Address with ForPath and a map for ShippingRecord instead.", because `ForMember` takes only a
  member of the destination. A property with no setter names the class that declares it.
- **`AssertConfigurationIsValid` passes** for the cases that fail while mapping, because whether `Shipping` is `null`
  is known only then. Write a test that maps one object. A `Condition` that is false skips the path before it is
  walked, so it doesn't throw.

**To get a `null` `Shipping` for a missing address, or to fill a type without a public parameterless constructor,
such as a positional record,** map the nested type:
- declare `CreateMap<Address, ShippingDto>()`;
- on the order map, use `.ForMember(dto => dto.Shipping, member => member.MapFrom(order => order.Customer.Address))`.

## Reverse maps

`ReverseMap()` declares the opposite map, by convention. That map is checked like any other:
`AssertConfigurationIsValid`, which `AddMapper(assembly)` calls, reports each member of the source type that it can't
fill. AutoMapper doesn't check reverse maps, so a profile moved from AutoMapper can fail at startup, for example with
"CustomerDto -> Customer: unmapped destination members [Address]". Ignore or map such members on the expression
`ReverseMap()` returns:

```csharp
CreateMap<Customer, CustomerDto>()
    .ReverseMap()
    .ForMember(customer => customer.Address, member => member.Ignore());
```

The forward map's configuration isn't reversed: a `MapFrom` on the forward map doesn't fill the reverse one.

## Collections and object graphs

- **Collections.** Lists and arrays map element by element, through the element types' maps, for example
  `mapper.Map<List<OrderDto>>(orders)`.
- **Nullable structs.** A nullable struct destination, such as `PointDto?`, maps as its struct does. An empty
  `CreateMap<Point, PointDto?>()` changes nothing (from 0.2.0). Configure that map, for example with `ConvertUsing`,
  to map the nullable struct its own way.
- **Not supported:**
  - `IQueryable` projection (`ProjectTo`). Filter in the query, materialise it, then map;
  - preserving references in a cyclic graph.

## Cycles and the nesting limit

**A reference cycle throws `MappingRecursionException`, at any `MaxDepth`.** EF Core sets up such cycles when it fixes
up navigations, as with an order's lines pointing back to it. Ignore the back-reference, or map to a DTO without it.

```csharp
public sealed class OrderLinesProfile : MappingProfile
{
    public OrderLinesProfile()
    {
        // Each line points back to its order. Ignore the back-reference: a reference cycle throws
        // MappingRecursionException at any MaxDepth.
        CreateMap<Order, OrderWithLinesDto>();
        CreateMap<OrderLine, OrderLineDto>()
            .ForMember(dto => dto.Order, member => member.Ignore());
    }
}
```

**A graph that is legitimately deep,** such as a category tree, needs a higher limit:
- **The default and the range:** 10 by default; set `MappingConfiguration.MaxDepth`, from 1 to 256 (from 0.3.0).
- **What counts as a level:** a nested object does. A collection doesn't, but the objects inside it do, and so does
  each entry of a dictionary.
- **When the stack runs short first:** a graph that needs more stack than the thread has throws
  `InsufficientExecutionStackException`, not a stack overflow (from 0.3.0).

## Per-call values

```csharp
public sealed class OrderNoteProfile : MappingProfile
{
    public OrderNoteProfile()
    {
        // A per-call value, passed with options.Items when Map is called.
        CreateMap<Order, OrderNoteDto>()
            .ForMember(dto => dto.Note, member => member.MapFrom((order, context) => context.Items["note"]));
    }
}
```

```csharp
var note = mapper.Map<OrderNoteDto>(order, options => options.Items["note"] = "from caller");
```

The same `Items` reach every context-aware resolver in the graph, nested objects and collection elements included.

## Mapping onto an existing object

```csharp
var returned = mapper.Map(order, existingDto); // overwrites existingDto's members and returns it
```

- **Members.** Mapped members are overwritten. Ignored members, and members whose `Condition` is false, keep their
  values. A `null` source returns the object unchanged.
- **Members the constructor would set (from 0.6.0).** The object's constructor doesn't run, so a member that matches
  a parameter of the constructor the map uses is written through its setter, with the value the constructor would
  get. An entity's `Id` passed to its constructor is now overwritten: `Ignore` keeps it. But `Ignore` also passes the
  parameter's default when the same map creates an object, so to pass the `Id` when creating and keep it when
  updating, map the update from a source type of its own, such as `CustomerUpdate`, and ignore `Id` on that map. A
  get-only member is left as it is, and so is a member whose type can't hold the parameter's, such as an `EmailAddress` that the constructor
  builds from a `string`. Before 0.6.0 such members kept their values, and their `MapFrom`, `Condition` and `Ignore`
  were dropped.
- **A collection member of the object** is replaced with a new collection, not filled.
- **An existing collection as the destination,** such as `mapper.Map(orders, existingList)`, is cleared, filled and
  returned, when it isn't an array or read-only.
  - Every element is mapped before the list is cleared. So an element that fails leaves the list as it was.
  - An array or a read-only collection gives a new collection instead.
- **`ConvertUsing`.** A pair configured with it returns the converter's result, and leaves the object as it was.

## Value conversions

When the source and destination member types differ, the mapper converts:
- between nullable and non-nullable values;
- between convertible types, such as `int` and `long`;
- to an enum, from a number or from text, ignoring case;
- to `Guid`, from text;
- to text, from numbers, `DateTime`, enums and `Guid`, in the invariant culture. `DateTimeOffset`, `DateOnly` and
  `TimeSpan` aren't converted to text: the map throws `InvalidOperationException`, so use `MapFrom` with a format.

A value it can't convert throws the runtime's exception for that conversion. For example:
- `FormatException` for text that isn't a `Guid`;
- `ArgumentException` for text that names no enum member;
- `OverflowException` for a number too large for its destination.

## Exceptions

| Exception | When |
| --- | --- |
| Your own exception, as thrown | Your constructor, property getter or setter, collection, or delegate throws. Before 0.2.0, an exception from a constructor, getter, setter or collection arrived wrapped in `TargetInvocationException`; delegates already threw it as it was |
| `MappingRecursionException` | A reference cycle, or a graph deeper than `MaxDepth` |
| `InsufficientExecutionStackException` (from 0.3.0) | The thread's stack runs short before `MaxDepth` is reached |
| `InvalidOperationException` "Mapping configuration is invalid: …" | `AssertConfigurationIsValid`, or `AddMapper`, finds an unmapped destination member, an unknown `ForCtorParam` name, or (from 0.5.0) a `ForMember` on a member the map can't set: "ForMember names members the map can't set [Town]". That is a get-only property that isn't a parameter of the constructor the map uses, as when its class also has a parameterless constructor, a field, or a setter private to a base class. From 0.6.0, also a `ForMember` and a `ForCtorParam` for one member, "ForMember and ForCtorParam both configure [City]"; a constructor parameter that gets no value, "constructor parameters with no value [Email]"; and a `ForMember` that gives no value, "ForMember gives no value for [Shipping]", such as a `Condition` alone on a member that the source doesn't have, which before was reported as unmapped or, on a `ForPath` root, as a member the map can't set, and on a record's member that a `ForPath` fills wasn't reported and had no effect. On a `ForPath` root, put the `Condition` on the `ForPath`. From 0.6.0, each line writes its types as C# does, such as "Order -> Paged<OrderDto>" |
| `InvalidOperationException` "Can't map … ForPath …" (from 0.5.0) | `ForPath` meets a `null` object it can't create and keep. See "When `ForPath` fails" |
| `InvalidOperationException` | The mapper can't map a pair at all |
| `ArgumentException` | `ForMember` selects a nested member: use `ForPath`. From 0.5.0, also a `ForPath` to a leaf with no setter or inside a struct, or without `MapFrom` or `Ignore`. From 0.6.0, also a `ForCtorParam` without `MapFrom`, and a `ForPath` whose path isn't a chain of properties starting at the destination |
| `ArgumentOutOfRangeException` | `MaxDepth` is set outside 1 to 256 |

## Not in scope

- **`IQueryable` projection or translation to SQL.** The mapper works on objects in memory.
- **Cyclic object graphs,** and graphs nested deeper than `MaxDepth`.
- **Trimming and Native AOT.** The engine uses reflection, and compiles `MapFrom` expressions.
