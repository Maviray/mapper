# Behaviour

How the mapper behaves, with a sample for each case that needs configuration. The samples use these types:
- `Order { Id, PlacedOn, Customer, Lines, InternalNote }`;
- `Customer { Id, Name, Address? }`;
- `Address { Street, City }`;
- `OrderLine { Order, Product, Quantity }`, where each line points back to its order.

## Conventions

- **Same name, any case.** A public settable destination property takes the source property with the same name,
  ignoring case.
- **No flattening.** `CustomerName` isn't filled from `Customer.Name`. Use `ForMember` with `MapFrom`.
- **Unconfigured pairs map by convention.** A pair you never declared, such as a nested object or a collection's
  element, is mapped by member names, and its map is cached. `AssertConfigurationIsValid` checks only declared maps.
- **Base types.** A map declared for a base class or an interface is used for derived types. An EF Core lazy-loading
  proxy maps with its entity's map.
- **A pair declared twice.** The last declaration wins, and `AssertConfigurationIsValid` checks both.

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

**`ForPath` always creates `Shipping`.** When the customer has no address, `Shipping` is created with `null` members,
even if they are declared as non-nullable strings.

**To get a `null` `Shipping` instead,** map the nested type:
- declare `CreateMap<Address, ShippingDto>()`;
- on the order map, use `.ForMember(dto => dto.Shipping, member => member.MapFrom(order => order.Customer.Address))`.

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
- **A collection member of the object** is replaced with a new collection, not filled.
- **An existing collection as the destination,** such as `mapper.Map(orders, existingList)`, is cleared, filled and
  returned, when it isn't an array or read-only.
  - Every element is mapped before the list is cleared. So an element that fails leaves the list as it was
    (from 0.2.0).
  - An array or a read-only collection gives a new collection instead.
- **`ConvertUsing`.** A pair configured with it returns the converter's result, and leaves the object as it was.

## Value conversions

When the source and destination member types differ, the mapper converts:
- between nullable and non-nullable values;
- between convertible types, such as `int` and `long`;
- to an enum, from a number or from text, ignoring case;
- to `Guid`, from text;
- to text, from numbers, dates, enums and `Guid`, in the invariant culture.

A value it can't convert throws the runtime's exception for that conversion. For example:
- `FormatException` for text that isn't a `Guid`;
- `ArgumentException` for text that names no enum member;
- `OverflowException` for a number too large for its destination.

## Exceptions

| Exception | When |
| --- | --- |
| Your own exception, as thrown (from 0.2.0) | Your constructor, property getter or setter, collection, or `MapFrom`/`ConvertUsing` delegate throws. Before 0.2.0 it arrived wrapped in `TargetInvocationException` |
| `MappingRecursionException` | A reference cycle, or a graph deeper than `MaxDepth` |
| `InsufficientExecutionStackException` (from 0.3.0) | The thread's stack runs short before `MaxDepth` is reached |
| `InvalidOperationException` "Mapping configuration is invalid: …" | `AssertConfigurationIsValid`, or `AddMapper`, finds an unmapped destination member or an unknown `ForCtorParam` name |
| `InvalidOperationException` | The mapper can't map a pair at all |
| `ArgumentException` | `ForMember` selects a nested member: use `ForPath` |
| `ArgumentOutOfRangeException` | `MaxDepth` is set outside 1 to 256 |

## Not in scope

- **`IQueryable` projection or translation to SQL.** The mapper works on objects in memory.
- **Cyclic object graphs,** and graphs nested deeper than `MaxDepth`.
- **Trimming and Native AOT.** The engine uses reflection, and compiles `MapFrom` expressions.
