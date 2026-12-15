# Issue 52: Honour or report a ForMember on a member the constructor sets. Execution log

**Date:** 2026-12-15. **Plan:** [issue 52](../plans/2026-12-15-issue-52-constructor-members.md). **Branch:** `feature/52-constructor-members`, cut from `develop` at f98ec3c. Its first commit (1636556) holds the design and the 0.6.0 index, and the second (9f10e11) the plan.

## Task 1: `ForCtorParam` needs `MapFrom` (ffb0e37)

- **Red:** both tests in `CtorParamValidationTests` failed, because nothing was thrown.
- **Green:** `ForCtorParam` compares the parameter's resolver before and after its options run, and throws CP-05's `ArgumentException` when this call didn't call `MapFrom`. The suite passed, with 207 tests and 0 warnings.

## Task 2: `Ignore` and `Condition` on a member the constructor sets (683d01b)

- **Red:** five of the nine tests in `CtorMemberOptionTests` failed: the three `Ignore` tests and the false `Condition` test got the value, as planned. The fifth, `Ignore_does_not_change_which_constructor_is_used`, also asserts that `Town` is `null`. Its check that the shorter constructor is used already passed.
- **Green:** `ResolveConstructorArgument` gives each parameter its resolver and condition: a `ForCtorParam` wins, an ignored `ForMember` gives none, and any other gives its `MapFrom`, else the source member, with its `Condition`. `CreateDestination` checks the condition before calling the resolver. Choosing the constructor still uses `ResolveCtorParamValue`, which doesn't look at `Ignore`. The suite passed, with 216 tests.
- **Ruling:** the plan expected four failures. The fifth is the new behaviour the same test pins, so the test stands as written.

## Task 3: `AssertConfigurationIsValid` reports the conflicts (b985d9e)

- **Red:** the six reporting tests failed, because nothing was thrown. The seven valid tests passed, as planned.
- **Green:** `TypeMapFactory` records `MembersAlsoConfiguredByForCtorParam` (CP-03) and `ConstructorParametersWithoutValue` (CP-04), and `AssertConfigurationIsValid` lists them after the three kinds of 0.5.0. The suite passed, with 229 tests.
- **Ruling:** the `ConstructUsing` case uses a class with get-only members instead of the record `NeedsZip`. Under `ConstructUsing`, a record's `init` members are settable, so `Zip` would be reported as unmapped, as in 0.5.0.
- **Ruling:** `HasValue` takes a `Dictionary`, because analyzer rule CA1859 is an error and `Compile` is its only caller.
- **Step 4's check:** no existing profile in either test project is reported by the new lines.

## Task 4: Mapping onto an existing object writes the constructor's members (f7937fb)

- **Red:** the five tests that expect a written value failed, with the old value kept. The five others passed, as planned.
- **Green:** `TypeMap.ConstructorMemberMaps` holds a property map for each member with a setter that matches a parameter of the constructor the map uses, built from `ResolveConstructorArgument`. `ApplyMap` applies them before the other property maps, only to an existing object. Both lists go through one method. The suite passed, with 239 tests, `AllocationTests` included.

## Task 5: The skill, this log and the index

- **Samples:** the packages were packed from this branch as `0.6.0-local.1`. A new file of checks covers each statement the skill adds:
  - `Ignore` and a false `Condition` on a record member;
  - `ForCtorParam` winning over a `ForMember`, and the CP-03 line;
  - CP-05's exception, the CP-04 line and its `Ignore` fix;
  - mapping onto an existing object, with and without `Ignore` on the `Id`.

  `all samples passed`, with 52 checks.
- **The skill:**
  - `behaviour.md`: "Records and constructors" says what `ForMember` does on a member the constructor sets and which parameters are reported. "Mapping onto an existing object" says that such members are written. The error table gains the new lines.
  - `api.md`: the `ForCtorParam`, `Ignore`, `Condition` and `AssertConfigurationIsValid` rows, and the `ForCtorParam` options.
  - `SKILL.md`: two common-mistakes rows.
- **Checks:** the 14 C# blocks are all in the samples. The description is 607 characters and starts "Use when". `claude plugin validate` passes, with the warnings 0.5.0 accepted.

## Final review

A fresh reviewer read the whole branch, f98ec3c to b595584, against the design, the plan's review focus and the rulings above. It built the code and probed it outside the repository. Verdict: ready with fixes. It found nothing critical, and the five review-focus cases behave as planned. The new-object path allocates as before.

- **Fixed: mapping onto an existing object threw for a constructor that wraps its argument (5da31da).** With `Contact(string email)` setting `EmailAddress Email { get; private set; }`, CP-14 wrote the `string` into the `EmailAddress` member and threw "No mapping configured". The check passed, and a new object mapped. This is a common shape for an entity, and `Map(dto, entity)` worked in 0.5.0. Such a member is now left as it is: CP-14 writes a member only when its type can hold the parameter's. `Map_onto_an_existing_object_keeps_a_member_whose_type_differs_from_its_parameter` failed with the reviewer's exception, then passed. The test bed's new check failed on `0.6.0-local.1`, then passed on `0.6.0-local.2`. CP-14 is amended to say so.
- **Fixed: the advice to keep an `Id` with `Ignore` didn't say what it does on create.** `Ignore` on a member the constructor sets also passes the parameter's default when the same map creates an object (CP-01), so a user who followed the advice would lose the `Id` silently on create. The `IObjectMapper` remarks, the skill and CP-14 now say so, and advise mapping updates from a source type of their own. The behaviour already held, so its test-bed checks passed on both packages. The test bed runs 55 checks.
- **Ruling:** an ignored `ForPath` doesn't count as filling its root for CP-04, because it gives no value. A settable root with only an ignored path is reported as unmapped in the same way. CP-04's wording is tightened to "a `ForPath` with `MapFrom`".
- **Left as they are:** the reviewer set these aside, and they stand.
  - A constructor that normalises its argument, such as trimming it, is bypassed on an existing object, because CP-14 writes the value the constructor would get.
  - A nested member is replaced, not merged, as any mapped member is.
  - A `null` value for a non-nullable value-type member keeps the old value, as any member does.
  - A `ForCtorParam` that throws CP-05 has already been added to the map. This matters only to code that catches the exception and keeps using the profile.
  - A resolver that returns `null` passes the type's default, not the declared one. That predates this work.
  - The README, the type names in messages, the order test and the `ForPath` path rule belong to CP-13 and to #53 and #54.
- **For the release:** CP-13's upgrade note should say both things the reviewer raised. A member the constructor sets is now written on an existing object, unless its type can't hold the parameter's. `Ignore` keeps it but also passes the default on create.
