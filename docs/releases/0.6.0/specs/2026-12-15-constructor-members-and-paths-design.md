# Constructor members and paths: design

**Status:** approved, 2026-12-15. Release 0.6.0. Work items: [#52](https://github.com/Maviray/mapper/issues/52) (CP-01 to CP-05, CP-14), [#53](https://github.com/Maviray/mapper/issues/53) (CP-06) and [#54](https://github.com/Maviray/mapper/issues/54) (CP-07 to CP-11). CP-12 is split across the three, and CP-13 is a release step.

## Intent

0.5.0 made `ForPath` and `ForMember` fail where they dropped a value. Its final review found two more silent drops that predate it, and four minor findings ([#46's log](../../0.5.0/execution-logs/2026-12-14-issue-46-no-silent-drops.md)). Probes of the 0.5.0 code found these:

| Configuration | What happens in 0.5.0 |
| --- | --- |
| `ForCtorParam("town", …)` and `ForMember(d => d.Town, …)` on the same map | The constructor gets the `ForCtorParam` value, and the `ForMember` value is dropped |
| `ForMember(d => d.Town, o => o.Condition(…))`, where the map sets `Town` through its constructor | The condition is ignored: the value is passed when it is false |
| `ForMember(d => d.Town, o => o.Ignore())`, where the map sets `Town` through its constructor | The constructor still gets the source's `Town` |
| `record NeedsZip(string City, int Zip)`, mapped from a source without `Zip` | `Zip` is 0, and `AssertConfigurationIsValid` passes. A settable `Zip` property would be reported as unmapped |
| `ForCtorParam("town", o => { })`, options without `MapFrom` | Nothing happens |
| `ForPath(d => Global.Box.City, …)`, through a static property | The value is written into the static object, and the destination isn't touched |
| `ForPath(d => ((Box)d.Shipping).City, …)` or `ForPath(d => d.GetShipping().City, …)` | `TargetException` while mapping, naming neither the path nor the fix |
| `Map(source, existing)` onto a destination whose class has only a constructor `(string town)` and a settable `Town` | `Town` isn't written: the constructor doesn't run, and the setter is skipped because the constructor sets `Town`. Its `MapFrom`, `Condition` and `Ignore` are dropped with it |

The library promises to fail fast and plainly, and to treat a record like a class. This design makes each case either do what the configuration says, or fail as early as the case allows with a message that names the fix. It also closes the four minor findings: type names in messages, "record" used loosely in the docs, SD-03's docs and one of its lines, and two missing tests.

## Goals, non-goals, anti-goals

- **Goals:**
  - `Ignore` and `Condition` mean the same for a member the constructor sets as for a member a setter sets;
  - every case in the table either works as configured or fails, with the member, the map or the expression named;
  - the error messages write types as C# does;
  - the skill and the XML docs say what the code does.
- **Non-goals:**
  - changing which constructor the mapper uses. A parameterless constructor is still preferred unless the map has a `ForCtorParam`;
  - throwing while mapping for a constructor parameter that gets no value. It still gets its type's default, so an unchecked configuration maps as before;
  - `Condition` or `Ignore` on `ForCtorParam`, which has only `MapFrom`;
  - `ForPath` through a cast or a method call. A path with one is rejected, not supported;
  - the messages that already write full type names: "No mapping configured…", `MappingRecursionException` and the conversion errors.
- **Anti-goals:** rejecting a configuration that works today. At risk:
  - a `ForMember` with `MapFrom` on a member the constructor sets, which feeds the parameter;
  - `ForMember(…, o => o.Ignore())` on a get-only member with no constructor parameter;
  - `ForPath(d => ((IHasShipping)d).Shipping.City, …)`, a cast of the destination itself, which the compiler writes in a generic helper;
  - a constructor parameter with a declared default and no source member;
  - a record parameter whose member a `ForPath` fills, such as `record Dest(ShippingDto? Shipping)` with `ForPath(d => d.Shipping.City, …)`: the constructor gets `null`, and `ForPath` creates the object through the `init` setter.

## Constraints

- The 0.3.0 rules hold: .NET 10, analyzers at `10.0-recommended` with warnings as errors, nullable, XML docs, and the core package's no-dependency rule.
- Each behaviour lands after a test that fails without it. Exact messages are asserted with `.Which.Message.Should().Be(...)`, because `WithMessage` ignores case.
- This is a behaviour change: configurations that 0.5.0 accepted now fail `AssertConfigurationIsValid`, or throw when declared. Before 1.0 that is a minor release, 0.6.0.
- `CONTRIBUTING.md`: a change to documented behaviour updates the Claude Code skill in the same pull request. Every C# block the skill gains is copied from a sample that runs in its test bed.

## Approaches

For a `ForMember` on a member the constructor sets:

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| **A. Honour what is clear, report what conflicts** | `Ignore` and a false `Condition` pass the parameter's default, which is what "not set" means for a property. Two declarations for one member, and a parameter that gets no value, are reported at startup. Profiles that relied on a silent default fail the check, with the member named | **Chosen** by the maintainer, 2026-12-15 |
| B. Report all three | The simplest rule, but there would be no way to say "skip this parameter", and records would behave unlike classes | Rejected |
| C. Document the precedence | `ForCtorParam` wins, `Condition` and `Ignore` don't apply. Keeps the silent drops that 0.5.0 set out to remove | Rejected |

For `ForPath`, there is one sensible way: check the path's shape when it is declared, as `ForMember` already checks its member. Supporting a cast or a method call would need rules for creating the cast type when it is `null`, for a value no one asked for.

## Decisions

### Constructor members (#52)

In this section, a member and a constructor parameter **match** when their names are equal ignoring case, as constructor matching already does. **The constructor the map uses** is the one it calls: none when the map uses the parameterless constructor or `ConstructUsing`.

**CP-01 · `Ignore` on a member the constructor sets.** When a `ForMember` with `Ignore` matches a parameter of the constructor the map uses, that parameter gets its declared default, else its type's default, and never the source member of the same name. Which constructor the map uses doesn't change: when the mapper chooses one, an ignored parameter counts as one it can fill exactly when it does today, that is, when the source has a member of the same name.

**CP-02 · `Condition` on a member the constructor sets.** When a `ForMember` with a `Condition` matches a parameter of the constructor the map uses, the condition is evaluated on the source before the constructor is called. When it is false, the parameter gets its declared default, else its type's default, and the value isn't computed. When it is true, the parameter gets the `ForMember`'s `MapFrom` value, else the source member of the same name, as today.

**CP-03 · `ForMember` and `ForCtorParam` for one member.** When a `ForMember` of any kind (`MapFrom`, `Condition` or `Ignore`) matches a parameter that a `ForCtorParam` configures, on the constructor the map uses, `AssertConfigurationIsValid` reports:

> Src -> Dest: ForMember and ForCtorParam both configure [Town]

The name is the `ForMember`'s. While mapping, the `ForCtorParam` value is still used, so an unchecked configuration maps as before.

**CP-04 · A constructor parameter that gets no value.** On the constructor the map uses, a parameter gets no value when:
- no `ForCtorParam` with `MapFrom` configures it;
- no `ForMember` with `MapFrom` or `Ignore` matches it;
- no `ForPath` fills the member it matches, that is, no `ForPath` with `MapFrom` starts at that member;
- the source has no member of the same name;
- and it has no declared default.

`AssertConfigurationIsValid` reports each one, with the parameter's name as declared:

> Src -> NeedsZip: constructor parameters with no value [Zip]

A parameter whose type is nullable is reported too, as a nullable property would be. The fixes are a source member, `ForCtorParam`, `Ignore`, or a declared default. While mapping, the parameter still gets its type's default.

**CP-05 · `ForCtorParam` needs `MapFrom`.** After its options run, `ForCtorParam` throws `ArgumentException` when they didn't call `MapFrom`. The parameter name is `paramOptions`. The message, for `"town"`:

> ForCtorParam 'town' needs MapFrom.

**CP-14 · Mapping onto an existing destination writes the members the constructor would set.** When `Map(source, destination)` is given an existing object, the constructor doesn't run. Each member that matches a parameter of the constructor the map uses is then written through its setter, when it has one the mapper sees, as any other member is:
- the value is the one the constructor would have got: the `ForCtorParam` value, else the `ForMember` `MapFrom` value, else the source member of the same name, converted to the member's type;
- `Ignore`, a false `Condition`, or a parameter that gets no value (CP-04) leaves the member as it is, as for any other member;
- a member without a setter is left as it is: an existing object's get-only members can't change;
- a member whose type can't hold a value of the parameter's type is left as it is, such as an `EmailAddress` that the constructor builds from a `string`: the constructor converts the value in a way the mapper can't repeat. The type can hold it when it is the parameter's type or a type the parameter's type is assignable to, or when the two differ only by `Nullable`. Added 2026-12-15 after the final review, which found that writing such a member threw while mapping.

A map onto an existing object that relied on such a member being left alone, such as an entity's `Id`, now writes it. `Ignore` keeps it, and also passes the parameter's default when the same map creates an object (CP-01). To pass the `Id` when creating and keep it when updating, map the update from a source type of its own and ignore the member there.

### Paths (#53)

**CP-06 · A `ForPath` path starts at the destination.** `ForPath` accepts a lambda whose body, after a cast around the whole body, is a chain of instance properties ending at the lambda's parameter. The parameter may be cast to a type the destination type is assignable to, a base class or an interface it implements, as the compiler writes in a generic helper. Anything else in the chain throws `ArgumentException` when `ForPath` is declared, with the parameter name `destinationPath`:
- a static property;
- a field;
- a method call or an indexer;
- a cast inside the chain;
- a cast of the parameter to any other type, such as a derived class;
- a captured variable.

The message, for `d => ((Box)d.Shipping).City`:

> ForPath 'd => Convert(d.Shipping, Box).City' must be a chain of properties starting at the destination, such as d => d.Shipping.City.

The expression is written as `Expression.ToString()` writes it, as the other `ForPath` messages do. This replaces the message a field gives today, "must be a property-access chain", whose parameter name is `expression`.

### Minor findings from #46's review (#54)

**CP-07 · Types are written as C# writes them.** Messages that name a type by its short name write:
- `Env?` for `Nullable<Env>`;
- `Wrapper<Box>` for a generic type, with its arguments written by the same rule;
- `Box[]` for an array;
- `Type.Name` for any other type.

This covers the `ForPath` messages of SD-04 and SD-10, both the map's types and the type they name, and the lines of `AssertConfigurationIsValid`.

**CP-08 · "Can't create" says why.** SD-04's message for a type the mapper can't create drops the article, which read "a IShip", and gives the reason:

> Can't map Order to OrderShippingDto: ForPath 'dto => dto.Shipping.City' needs Shipping, which is null, and the mapper can't create ShippingRecord: it has no public parameterless constructor. Map Shipping with ForMember and a map for ShippingRecord instead.

The reasons are "it is an interface", "it is abstract", "it is a nullable struct" and "it has no public parameterless constructor", checked in that order. SD-10's advice is unchanged.

**CP-09 · A `ForMember` that gives no value.** A `ForMember` that isn't `Ignore` and has no `MapFrom`, on a member the map sets through a setter, gives no value when the source has no member of the same name. The usual case is a `Condition` alone. `AssertConfigurationIsValid` reports it:

> Src -> Dest: ForMember gives no value for [Shipping]

Each such member is reported in this line only. Before, it was reported as unmapped, or, when `ForPath` fills it, as a member the map can't set. On a `ForPath` root the fix is to put the `Condition` on the `ForPath`.

The same `ForMember` on a member the constructor sets is reported in this line when a `ForPath` fills that member and no `ForCtorParam` configures it. The parameter gets no value whatever the `Condition` says, and the `ForPath` then fills the member, so the `Condition` has no effect. Without a `ForPath`, CP-04 reports the parameter instead. Added 2026-12-15 after the final review, which found that a record's member was reported nowhere.

**CP-10 · The docs say "a type without a public parameterless constructor".** Where the skill and the `ForPath` remarks say "record" for a type the mapper can't create, they say "a type without a public parameterless constructor, such as a positional record". SD-03's docs, in the `ForMember` remarks and the skill, say "a parameter of the constructor the map uses", with the example of a get-only member whose class also has a parameterless constructor.

**CP-11 · The order of the lines, and the two-constructor case.** `AssertConfigurationIsValid` lists its lines in this order:
1. unmapped destination members;
2. `ForCtorParam` names no constructor parameter;
3. `ForMember` names members the map can't set;
4. `ForMember` and `ForCtorParam` both configure (CP-03);
5. constructor parameters with no value (CP-04);
6. `ForMember` gives no value (CP-09).

One test pins the whole order. Another pins that a `ForMember` on a get-only member is reported when its class has both a parameterless constructor and one with a matching parameter, because the map uses the parameterless one.

### Docs and release

**CP-12 · The skill and the XML docs.** Each issue updates what it changes:
- **#52:**
  - `behaviour.md`'s "Records and constructors" says what `Ignore` and `Condition` do on a member the constructor sets, and which parameters are reported. "Mapping onto an existing object" says that such members are written through their setters (CP-14);
  - `api.md`'s `ForCtorParam` row says it needs `MapFrom`;
  - `SKILL.md` gains common-mistakes rows for a `ForMember` beside a `ForCtorParam`, and for a record parameter with no source member;
  - the `ForMember`, `ForCtorParam` and `AssertConfigurationIsValid` XML docs follow.
- **#53:** `behaviour.md`'s `ForPath` failures, `api.md`'s `ForPath` row, and the `ForPath` `<exception>` docs state the rule of CP-06.
- **#54:** the error table and the quoted messages follow CP-07 to CP-09, and the wording follows CP-10.

Each new statement is checked in the skill's test bed, against packages packed from the branch.

**CP-13 · The README, on `release/v0.6.0`.** "Records and immutable types" says what `Ignore` and `Condition` do on constructor members and that a parameter with no value is reported. "Nested destinations" says the path must start at the destination. The status, the roadmap and the install version gain 0.6.0, with an upgrade note: configurations that 0.5.0 accepted while dropping a value now fail the check, or throw when `ForCtorParam` or `ForPath` is declared, and mapping onto an existing object now writes the members its constructor would set.

## Calls made while writing this design

The maintainer chose approach A. A builder's read raised four questions. These three were settled while writing, from the goals above:
- **A `ForPath` root that a constructor parameter backs** counts as having a value (CP-04). A settable member in the same place isn't reported, and reporting it would reject a working record, which the anti-goals forbid.
- **`Ignore` doesn't change which constructor is used** (CP-01). Otherwise, with two constructors that take parameters, an ignored parameter could make the mapper switch to the longer one and drop what the shorter one set. That would break the non-goal.
- **A cast of the destination must be to a type it is assignable to** (CP-06). A cast to a derived class or an unrelated type would pass the declaration and still throw `TargetException` while mapping, the failure this design removes. The cost: a downcast that worked only when mapping onto an existing instance of the derived type is now rejected.

The fourth, mapping onto an existing destination, widens the scope. It is CP-14, which the maintainer accepted with the design.

## Left to the builder

- Where the type-name helper and the new checks live, and the names of internal members.
- The wording of the XML docs and of the skill, within CP-10 and CP-12.
- The test names, and how the tests are split across files.
