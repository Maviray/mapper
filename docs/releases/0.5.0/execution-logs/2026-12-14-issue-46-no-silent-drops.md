# Issue 46: Fail loudly where ForPath and ForMember drop a value. Execution log

**Date:** 2026-12-14. **Plan:** [issue 46](../plans/2026-12-14-issue-46-no-silent-drops.md). **Branch:** `feature/46-no-silent-drops`, cut from `develop` at 80c4286. Its first commit (aca13d9) holds the design and the 0.5.0 index, and the second (ab48574) the plan.

## Task 1: `ForPath` checks its path and options (69612eb)

- **Red:** the seven rejection tests in `PathDeclarationTests` failed, because no exception was thrown. The three acceptance tests passed, as planned: private, `init` and base-class private leaf setters, and a path through a struct whose next object exists.
- **Green:** `ForPath` checks the struct that holds the leaf (SD-02), then the leaf's setter (SD-01), before its options run, and the options after they run (SD-09). Its `<exception>` docs name the three cases. The suite passed, with 179 tests and 0 warnings.

## Task 2: `AssertConfigurationIsValid` reports a `ForMember` the map can't set (efe4f1d)

- **Red:** the three reporting tests in `MemberValidationTests` failed, because no exception was thrown. The four others passed, as planned. A public field in a test fixture needed `CS0649` suppressed, beside `CA1051`.
- **Green:** `TypeMapFactory` records `UnsettableMembers`: the `ForMember` members, not ignored, that are neither set through a setter nor passed to the constructor, and not already unmapped. `AssertConfigurationIsValid` lists them as a third kind of error. The suite passed, with 186 tests.
- **Step 4's check:** no existing profile in either test project is reported, so no test relied on the silent drop.

## Task 3: `Map` throws when `ForPath` meets a `null` object it can't create (8efd1c4)

- **Red:** the six throwing tests in `PathCreationTests` failed. Five got no exception; the abstract type got the runtime's `MissingMethodException`. The three others passed, as planned.
- **Green:** `PathMap` carries the `ForPath` expression's text, and `ApplyPath` throws SD-04's three messages, in the spec's order. The leaf's `CanWrite` check is gone, because Task 1 rejects such a leaf.
- **Ruling:** SD-04's struct case is a `null` object whose container is a copy of a struct, not any `null` object after a struct on the path. In `d.Env.Payload.Inner.City`, with `Env` a struct and `Payload` set, `Payload` is the same object through the copy, so an `Inner` created on it is kept. Throwing there would reject a working path, which the design's anti-goals forbid. `ForPath_creates_a_null_object_in_a_class_reached_through_a_struct` failed first (it threw), then passed. The design's SD-04 is amended to match. The suite passed, with 196 tests.

## Task 4: The skill, this log and the index (a432a0e)

- **Ruling:** the packages were packed from this branch as `0.5.0-local.1` into the existing test bed, instead of rebuilding it with the 0.4.1 script, which deletes the test bed and the samples the skill's blocks are checked against.
- **Red:** the 0.4.1 samples, run against the new packages, failed at the check that pinned the silent skip into a record: the map now throws SD-04's message.
- **Green:** that check now expects the exception and its message. New checks cover each statement the skill adds: the three declaration errors, the `ForMember` report, a get-only nested object the destination creates, and a setter private to a base class that convention mapping doesn't set. `all samples passed`, with 38 checks.
- **The skill:**
  - `behaviour.md`: when `ForPath` creates the nested object, when it fails (from 0.5.0), the errors table, and the base-class private setter;
  - `api.md`: the `ForMember`, `ForPath` and `AssertConfigurationIsValid` rows;
  - `SKILL.md`: two common-mistakes rows, and the fix for `ForMember` on a nested member.
- **Checks:** the 13 C# blocks are all in the samples. The description is 607 characters and starts "Use when". `claude plugin validate` passes, with the warnings for no version and no icon that 0.4.1 accepted.

## Final review

A fresh reviewer read the whole branch, 80c4286 to a432a0e, against the design, the plan's review focus and the rulings above. It built and probed the code outside the repository. Verdict: ready with fixes. It found nothing critical, and the five review-focus cases behave as planned.

- **Fixed: creating an object cost an error message (960aafd).** `ForPath` formatted the message for an object it can't create every time it created one, which is the normal case, and dropped it. The reviewer measured about 200 more bytes and 15 to 20% more time per map. The message is now built only when it throws. `ForPath_allocates_nothing_beyond_the_object_it_creates` compares a map that creates the object with one whose destination already holds it: it failed (20,800 more bytes over 100 maps), then passed.
- **Fixed: the advice was wrong below the first level (e91825d).** The messages named `ForMember` and the map's destination type at any depth. For `d.Shipping.Point.X`, `ForMember` rejects the member it advised, and a get-only `Inner` on `Shipping` was to be created in the destination's constructor. The design gains SD-10: a nested member is mapped with `ForPath` and its path, a run of structs names the outermost, and a property without a setter names the class that declares it. A member of the destination gets the same message as before. Seven new tests and the nullable-struct test failed on the message, then passed. A new test shows that the advised `ForPath` works. The skill says it, and the test bed checks it: it failed on `0.5.0-local.1`, then passed on `0.5.0-local.2`, with 40 checks.
- **Ruling:** SD-10 was decided here rather than left to the maintainer, as the reviewer suggested. The design's goal is that each message names the fix, and the fixed wording broke that.
- **Left as they are:** a `ForMember` overridden by a `ForCtorParam` of the same name predates this work and is a candidate for its own issue. So is a `ForPath` through a cast, which throws `TargetException`. The reflection run on each created object allocates nothing once warmed up.
- **Deferred minors:**
  - type names such as `Nullable`1` in the messages;
  - "record" used where the docs mean a type without a public parameterless constructor;
  - SD-03's docs, which say a parameter of the same name where the rule is a parameter of the constructor the map uses;
  - two tests: the order of the three kinds of error, and a get-only member with two constructors.
- **The suite:** 205 tests passed, with 0 warnings.
