# No silent drops: design

**Status:** approved, 2026-12-14. Release 0.5.0. Work items: [#46](https://github.com/Maviray/mapper/issues/46) (SD-01 to SD-07, SD-09) and [#47](https://github.com/Maviray/mapper/issues/47) (SD-08).

## Intent

The review of the Claude Code plugin in 0.4.1 found that `ForPath` can skip a value without telling anyone. Probes of the 0.4.1 code found these configurations, which drop a value while `AssertConfigurationIsValid` passes:

| Configuration | What happens today |
| --- | --- |
| `ForPath(d => d.Shipping.City, …)` where `Shipping` is `null` and its type is a record, or has no public parameterless constructor | `Shipping` stays `null`, even when the source has a city |
| The same, where `Shipping` is `null` and has no setter | `Shipping` stays `null` |
| `ForPath` to a leaf with no setter | The value is dropped |
| `ForPath(d => d.Point.X, …)` where `Point` is a struct | `X` is set on a boxed copy and lost, so it stays 0 |
| `ForPath(d => d.Env.Payload.City, …)` where `Env` is a struct and `Payload` inside it is `null` | `Payload` is created on a copy of `Env` and lost |
| `ForPath` with a `Condition` but no `MapFrom`, or with empty options | The path is never compiled, so it does nothing |
| `ForMember(d => d.Town, …)` where `Town` has no setter and no constructor parameter, is a field, or has a private setter declared on a base class | The member is ignored |

The library promises to fail fast and plainly. A dropped value is the opposite: the map looks configured, the startup check passes, and the destination is quietly wrong. This design makes each of these fail, as early as the case allows, with a message that says what to do.

The same review found a difference from AutoMapper that isn't a defect: `ReverseMap` declares a map that `AssertConfigurationIsValid` checks like any other. AutoMapper doesn't check reverse maps, so mapping code moved from AutoMapper can fail at startup. That one stays, and the skill says so (SD-08).

## Goals, non-goals, anti-goals

- **Goals:**
  - each configuration in the table fails, at declaration, in `AssertConfigurationIsValid` or while mapping;
  - each message names the map or the expression, the member and the fix;
  - the skill and the XML docs describe the new behaviour.
- **Non-goals:**
  - making `ForPath` create a record or another type that needs constructor arguments;
  - writing a struct back through a path, so that `ForPath(d => d.Point.X)` works;
  - making the mapper write a private setter declared on a base class. Reflection through the derived type doesn't see that setter, so convention maps skip the member today. Writing it would change what existing maps write, for example an entity's `Id`, and is a decision of its own;
  - checking `ForMember` or `ForCtorParam` on a map that uses `ConvertUsing`, which is exempt from every member check today;
  - changing what `ReverseMap` declares or how it is checked.
- **Anti-goals:**
  - rejecting a configuration that works today. Two are at risk:
    - a get-only nested object that the destination creates itself, such as `public Box Shipping { get; } = new();`, which `ForPath` fills correctly;
    - a struct in the middle of a path whose next object isn't `null`, such as `d.Env.Payload.City` with `Payload` set: the copy of `Env` refers to the same `Payload`, so the value lands.
  - an error that only some maps can hit at run time, when the problem is visible from the types.

## Constraints

- The 0.3.0 rules hold: .NET 10, analyzers at `10.0-recommended` with warnings as errors, nullable, XML docs, and the core package's no-dependency rule.
- Each behaviour lands after a test that fails without it. Exact messages are asserted with `.Which.Message.Should().Be(...)`, because `WithMessage` ignores case.
- This is a behaviour change: configurations that 0.4.1 accepted now throw. Before 1.0 that is a minor release, 0.5.0 (Semantic Versioning, item 4).
- `CONTRIBUTING.md`: a change to documented behaviour updates the Claude Code skill in the same pull request.

## Approaches

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| A. Throw while mapping | One change in `ApplyPath`. But a read-only leaf or a struct on the path, which can never work, only shows up when that map first runs, and `ForMember` isn't covered | Rejected |
| **B. Fail as early as each case allows** | A path that can never work is rejected when it is declared. A `ForMember` the map can't apply is reported by `AssertConfigurationIsValid`, because only the built map knows its constructor. A `null` object that can't be created throws while mapping, because only then is it known to be `null` | **Chosen** by the maintainer, 2026-12-14 |
| C. Report every risky path in `AssertConfigurationIsValid` | Earliest for all cases, but it would reject a get-only or record nested object that the destination's constructor creates, which works today | Rejected |

For `ReverseMap`:

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| **Keep checking reverse maps, and document it** | A gap in a reverse map fails at startup, with the members named, which is what the library promises | **Chosen** (SD-08) |
| Exempt reverse maps from the check, as AutoMapper does | Code moved from AutoMapper starts without changes, but a reverse map leaves members at their defaults silently | Rejected |

## Decisions

**SD-01 · `ForPath` rejects a leaf with no setter.** `ForPath` throws `ArgumentException` when the last property on the path has no setter at all. A private or `init` setter counts as a setter: `ForPath` sets the property it was given, so a private setter declared on a base class counts too. The check runs in `ForPath` itself, before its options, so it throws whatever the options are, `Ignore` included. The parameter name is `destinationPath`. The message, for `dto => dto.Shipping.City`:

> ForPath can't set City in 'dto => dto.Shipping.City': it has no setter.

**SD-02 · `ForPath` rejects a struct that holds the leaf.** `ForPath` throws `ArgumentException` when the property just before the leaf has a value type, so the leaf would be set on a copy. A struct further up the path isn't rejected, because a path through it works when the next object isn't `null` (anti-goals); SD-04 covers the case where it is. The struct check runs before SD-01's. The parameter name is `destinationPath`. The message, for `dto => dto.Point.X`:

> ForPath can't set X in 'dto => dto.Point.X': Point is a struct, so the value would be set on a copy. Map Point with ForMember and a map for its type instead.

The fix it names follows SD-10.

**SD-03 · `AssertConfigurationIsValid` reports a `ForMember` the map can't apply.**
- **What counts:** a `ForMember` that isn't `Ignore`, whose member the built map neither sets through a property setter nor passes to the constructor it uses. That covers:
  - a property with no setter and no constructor parameter of the same name;
  - a field;
  - a property whose setter is private to a base class, which the mapper doesn't see;
  - any other member `ForMember` accepts but the mapper doesn't write.
- **Constructor parameters** match names case-insensitively, as constructor matching already does. A map with `ConstructUsing` uses no constructor parameters, so a `ForMember` on a get-only member of such a map is reported.
- **Once only:** a member already reported as an unmapped destination member isn't reported again.
- **`ConvertUsing`:** a map that uses it is exempt, as it is from the member check today.
- **The line,** in the list `AssertConfigurationIsValid` throws, after the existing two kinds:

  > Src -> Dest: ForMember names members the map can't set [Town]

  Several members are joined with `, `, as in the existing lines. `AddMapper(params Assembly[])` runs the check, so the application fails at startup.

**SD-04 · `Map` throws when `ForPath` meets a `null` object it can't create.** While mapping, when an object before the leaf is `null`:
- **No setter:** it throws `InvalidOperationException`:

  > Can't map Order to OrderShippingDto: ForPath 'dto => dto.Shipping.City' needs Shipping, which is null and has no setter. Create Shipping in OrderShippingDto's constructor.

- **A type the mapper can't create** (abstract, an interface, or without a public parameterless constructor, such as a record): it throws `InvalidOperationException`:

  > Can't map Order to OrderShippingDto: ForPath 'dto => dto.Shipping.City' needs Shipping, which is null, and the mapper can't create a ShippingRecord. Map Shipping with ForMember and a map for ShippingRecord instead.

- **Inside a struct:** when the `null` object's container is a copy of a struct, because the property just before it on the path is a struct, an object created for it would be lost. It throws `InvalidOperationException`:

  > Can't map Order to OrderDto: ForPath 'dto => dto.Env.Payload.City' needs Payload, which is null inside a copy of the struct Env, so an object created for it would be lost. Map Env with ForMember and a map for its type instead.

  Env is the struct property that holds the `null` object. A class object reached through a struct is the same object, not a copy, so a `null` object inside it is still created: in `d.Env.Payload.Inner.City` with `Payload` set, `Inner` is created and kept.
- **The order:** a missing setter first, then a struct, then a type the mapper can't create. A property that fails more than one check gets the first message that applies.
- **Unchanged:** a `ForPath` whose `Condition` is false still returns before the path is walked, so it doesn't throw. An ignored `ForPath` isn't compiled, so it doesn't run. A `null` object that the mapper can create is still created. A nested object that isn't `null`, such as one the destination's constructor creates, is used as it is.
- **The names:** the source and destination types are the map's, written with `Type.Name`, as in `AssertConfigurationIsValid`. The expression is the `ForPath` expression's text.
- **Nested properties:** the fix each message names follows SD-10.

**SD-05 · The XML docs.**
- `ForPath`: an `<exception cref="ArgumentException">` for SD-01, SD-02 and SD-09, and remarks saying when a `null` object on the path is created and that `Map` throws otherwise (SD-04).
- `ForMember`: a sentence saying that `AssertConfigurationIsValid` reports a member the map can't set (SD-03).
- `AssertConfigurationIsValid`: its summary names the third check.

**SD-06 · The Claude Code skill.** In `plugins/maviray-mapper/skills/maviray-mapper/`:
- `references/behaviour.md`: "When `ForPath` creates the nested object" states SD-01 to SD-04 and SD-09 instead of the silent skip, and its error table gains the new messages. Its statement that private setters are mapped says that a private setter declared on a base class isn't;
- `references/api.md`: the `ForPath`, `ForMember` and `AssertConfigurationIsValid` rows;
- `SKILL.md`: the common-mistakes rows for a record or get-only nested object and for a get-only `ForMember`.

Every C# block the skill gains is copied from a sample that compiles and runs in the skill's test bed, as in 0.4.1.

**SD-07 · The README, on `release/v0.5.0`.** The README is edited only on a release branch. There:
- "Nested destinations" says that `ForPath` fails, at declaration or while mapping, where it can't set the value;
- "Reverse and custom maps" says that the reverse map is checked like any other;
- the status, the roadmap and the install version gain 0.5.0, with an upgrade note: a configuration that 0.4.1 accepted while dropping a value now throws.

**SD-08 · The skill says that `ReverseMap`'s map is checked ([#47](https://github.com/Maviray/mapper/issues/47)).**
- `SKILL.md`'s AutoMapper table gives `ReverseMap` its own row: the same name, but the reverse map is checked like any other, so ignore or map its unmapped members on the expression `ReverseMap()` returns.
- `references/behaviour.md` says the same, with a sample from the test bed that ignores a member on the reverse map.
- The library doesn't change. #47 is docs only, so it has no plan or log, and it merges on its own branch.

**SD-09 · `ForPath` needs `MapFrom` or `Ignore`.** After its options run, `ForPath` throws `ArgumentException` when they set neither `MapFrom` nor `Ignore`, for example only a `Condition`. Such a path is never compiled, so it does nothing. The parameter name is `pathOptions`. The message, for `dto => dto.Shipping.City`:

> ForPath 'dto => dto.Shipping.City' needs MapFrom or Ignore.

**SD-10 · The fix a message names fits where the property is.** Added after the final review of #46. The messages of SD-02 and SD-04 keep their wording for a member of the destination itself, and change below it:
- **Map it as a whole:** a member of the destination is mapped with `ForMember`. A nested member is mapped with `ForPath` and its path, because `ForMember` rejects a nested member: "Map Shipping.Address with ForPath and a map for ShippingRecord instead."
- **A run of structs:** each struct in it is reached as a copy of the one before, so the fix names the outermost, which a class object or the destination holds. For `dto => dto.Pair.Point.X`, with `Pair` and `Point` structs: "Point is a struct, … Map Pair with ForMember and a map for its type instead." A nullable struct is such a run: `dto => dto.MaybePoint.Value.X` names `MaybePoint`.
- **No setter:** the message names the class that declares the property, because only its constructor can create a get-only property: "Create Inner in ShippingDto's constructor."

## Calls made while writing this design

The maintainer chose approach B. These follow from it, and were settled while writing, after a builder's read raised them:
- **SD-02 rejects only the struct that holds the leaf,** and SD-04 throws for a `null` object inside a struct copy, so that a working path through a struct keeps working.
- **SD-03 reports a private setter declared on a base class,** and its line says "members the map can't set" so that it is true for every kind it covers. Making the mapper write such a setter is a non-goal.
- **SD-09 is added:** a `ForPath` without `MapFrom` or `Ignore` does nothing today, which is the same silent drop.
- **The exact messages, the order of the checks and the exception types** of SD-01 to SD-04 and SD-09.
- **While building #46:** SD-04's struct case covers only a `null` object whose container is the struct copy. The first wording, any struct earlier on the path, would have rejected the working path above. See the [log](../execution-logs/2026-12-14-issue-46-no-silent-drops.md).
- **After the final review of #46:** SD-10 was added. The messages above named `ForMember` and the map's destination type at any depth, which is wrong advice below the first level: `ForMember` rejects a nested member, and only the declaring class can create a get-only property.

## Left to the builder

- Where the checks live: in `ForPath`, in the map factory, in `ApplyPath`, or in helpers they call. What `PathMap` carries for SD-04's message.
- Whether the run-time `CanWrite` check of the leaf in `ApplyPath` stays, now that SD-01 rejects such a leaf.
- The names of the new tests and which test files they go in.
- The wording of the XML docs and of the skill, within SD-05, SD-06 and SD-08.
