# Issue 53: Reject a ForPath whose path doesn't start at the destination. Execution log

**Date:** 2026-12-15. **Plan:** [issue 53](../plans/2026-12-15-issue-53-forpath-paths.md). **Branch:** `feature/53-forpath-paths`, cut from `develop` at ace2ead, after #52's pull request (#55) merged. Its first commit (f19ebd9) records #55 as merged in the index and #53 as in progress. The suite started at 240 tests and 0 warnings.

## Task 1: `ForPath` checks the shape of its path (69a71ec)

- **Red:** the nine rejection tests in `PathDeclarationTests` failed, as planned. A field and a captured variable threw the old "must be a property-access chain" message for `expression`. The seven others were accepted. The five acceptance tests and the existing tests passed.
- **Green:** `ReflectionHelper.TryGetMemberPath` replaces `GetMemberPath`. It unwraps one cast around the body, walks the instance properties, unwraps casts of the parameter to a type its type is assignable to, and succeeds only at the lambda's parameter. Any other unary node, such as `ArrayLength`, is no longer unwrapped. `ForPath` throws CP-06's `ArgumentException` before SD-02 and SD-01. The suite passed, with 254 tests and 0 warnings. `ForPath_rejects_a_nullable_struct_that_holds_the_leaf` still passes (review focus 5).

## Task 2: The skill, this log and the index

- **Samples:** a new file of checks failed on `0.6.0-local.2`, packed from #52's branch, because the cast inside the path was accepted. Packed from this branch as `0.6.0-local.3`, it passes: a cast inside the path and a method call throw CP-06's message, and a generic helper constrained to an interface, and a cast of the destination to its base class, both map. `all samples passed`, with 59 checks.
- **The skill:**
  - `behaviour.md`: "When `ForPath` fails" names a path that isn't a chain of properties starting at the destination, quotes CP-06's message, and says that a cast of the destination to an interface or a base class is accepted. Its opening sentence says "except where noted", because before 0.6.0 such a path failed while mapping rather than dropping the value. The error table's `ArgumentException` row names it.
  - `api.md`: the `ForPath` row states the rule.
- **Checks:** the 14 C# blocks are all in the samples. The description is 607 characters and starts "Use when". `claude plugin validate` passes, with the warnings 0.5.0 accepted.
- **Ruling:** a test pins a cast of the destination to a base class, `ForPath_accepts_a_cast_of_the_destination_to_a_base_class`. CP-06, the XML docs and the skill all state it, and the plan's tests covered only an interface. It passed when written, because Task 1 already accepts it.

## Final review

A fresh reviewer read the whole branch, ace2ead to 30ff070, against CP-06, the plan's review focus and the rulings above. It built the code and probed it outside the repository, against this branch and against ace2ead. Verdict: ready with fixes. It found nothing critical, and each review-focus item behaved as planned. It also found that 0.5.0 accepted a negated leaf, `d => -d.Shipping.Zip`, and wrote the value into `Zip` without negating it, and accepted a static property and wrote into the static object. Both are now rejected. It agreed with both rulings.

- **Fixed: a generic helper constrained to an interface with a get-only member failed (263a46c).** The path read its first property from the interface, as 0.5.0 did. With `IHasAddress { Box? Address { get; } }` and a class that also sets `Address`, `Map` threw "needs Address, which is null and has no setter. Create Address in IHasAddress's constructor." With `where T : class, IHasAddress` it threw the same, and a path of one property was rejected when declared as having no setter. When the destination implements the property with a public one of its own, the path now uses that one. Three tests failed before the fix, and the suite passed after it, with 258 tests. The samples, packed as `0.6.0-local.4`, still pass.
- **Deferred minors:**
  - The note in `behaviour.md` on what a rejected path did before 0.6.0 names only a cast and a method call. A static property wrote into the static object, and a field threw `ArgumentException` with another message.
  - The `<exception>` doc says "a cast of the destination to a type it isn't". The check is on the declared type, so "a type the destination type isn't assignable to" is more precise.
  - An explicit interface implementation with no setter, reached through the interface, advises creating the object in the interface's constructor.
- **Left as they are:** the reviewer set these aside, and they stand.
  - An explicit implementation that delegates to a public property of another name maps, but the check reports that property as unmapped. This predates this work, it is loud, and `Ignore` fixes it.
  - A path through a base cast to a property the derived class hides with `new` sets the base's property, which is the one the path names.
  - A cast around the whole body with a user-defined conversion behaves as in 0.5.0. CP-06 allows that cast.
  - A downcast of the destination is rejected even where mapping onto an existing derived object would have worked, as the design accepts.
  - Two casts around the whole body, and a cast of a struct destination to its nullable type, are rejected, as they were before.
