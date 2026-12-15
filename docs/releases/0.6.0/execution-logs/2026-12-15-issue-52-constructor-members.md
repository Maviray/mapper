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
