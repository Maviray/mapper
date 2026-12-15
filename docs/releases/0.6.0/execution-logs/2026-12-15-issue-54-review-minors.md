# Issue 54: Close the minor findings from #46's review. Execution log

**Date:** 2026-12-15. **Plan:** [issue 54](../plans/2026-12-15-issue-54-review-minors.md). **Branch:** `feature/54-review-minors`, cut from `develop` at 027ae22, after #53's pull request (#56) merged. Its first commit (46bedaf) records #56 as merged in the index and #54 as in progress. The suite started at 258 tests and 0 warnings.

## Task 1: Messages write types as C# does (da2e950)

- **Red:** the four tests in the new `TypeNameTests` failed, with ``Wrapper`1``, ``Pair`2`` and ``Holder`1``.
- **Green:** `TypeNames.Of` writes `Env?`, `Wrapper<Box>` and `Box[]`, each part by the same rule, and `Type.Name` otherwise. `ObjectMapper`'s `ForPath` messages use it for the map's types, the type it can't create and the class it names, and every line of `AssertConfigurationIsValid` builds its prefix in one shared helper. The suite passed, with 262 tests and 0 warnings.

## Task 2: "Can't create" says why (1c9ce3a)

- **Red:** seven tests in `PathCreationTests` failed, as planned: the four whose messages changed and the three new ones, on the article and the missing reason.
- **Green:** `CreateIntermediate` gives the first reason that applies: it is an interface, it is abstract, it is a nullable struct, or it has no public parameterless constructor. The reasons are fixed strings, so creating the object still costs nothing more; `ForPath_allocates_nothing_beyond_the_object_it_creates` passes. `ForPath`'s remarks say "a type without a public parameterless constructor, such as a positional record". The suite passed, with 265 tests.

## Task 3: A `ForMember` that gives no value, and the order of the lines (b3f69ba)

- **Red:** the three "gives no value" tests and the order test failed, as planned. The order test failed only because `Note` was listed as unmapped. The four other new tests passed.
- **Green:** `Compile` records a member with a setter, a `ForMember` that isn't ignored, and no value as `MembersGivingNoValue`, and counts it as applied, so it isn't also reported as a member the map can't set. `AssertConfigurationIsValid` lists the kind last. `ForMember`'s remarks say "a parameter of the constructor the map uses", give the two-constructor case, and say where a `Condition` on a `ForPath` root belongs. The suite passed, with 272 tests, and no existing test relied on the old report.

## Task 4: The skill, this log and the index

- **Samples:** the two checks that quote "can't create a ShippingRecord" now quote CP-08's message, and failed on `0.6.0-local.4`, packed from #53's branch. A new file of checks covers a generic type in a line, the "gives no value" line for a `Condition` alone on a `ForPath` root, its fix of putting the `Condition` on the `ForPath`, and a get-only member whose class also has a parameterless constructor. Packed from this branch as `0.6.0-local.5`, `all samples passed`, with 63 checks.
- **The skill:**
  - `behaviour.md`: "When `ForPath` fails" lists the reasons, quotes CP-08's message, and says "a type without a public parameterless constructor, such as a positional record", as does the paragraph after it. The error table's "Mapping configuration is invalid" row says "a parameter of the constructor the map uses", quotes the "gives no value" line and its fix, and says the lines write types as C# does.
  - `api.md`: the `ForMember` and `AssertConfigurationIsValid` rows follow.
  - `SKILL.md`: the rows for a `null` object on a path and a get-only `ForMember` follow CP-10, and a new row covers a `Condition` alone on a `ForPath` root.
- **Checks:** the 14 C# blocks are all in the samples. The description is 607 characters and starts "Use when". `claude plugin validate` passes, with the warnings 0.5.0 accepted. Every "record" left in the skill means a record.
- **Ruling:** the samples also check the two-constructor case, which the skill now states and the plan's samples didn't list.
