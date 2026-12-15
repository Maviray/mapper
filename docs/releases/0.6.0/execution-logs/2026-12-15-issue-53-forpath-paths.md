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
