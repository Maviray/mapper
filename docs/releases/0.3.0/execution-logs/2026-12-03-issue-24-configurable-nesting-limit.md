# Issue 24: Make the nesting limit configurable. Execution log

**Date:** 2026-12-03. **Plan:** [issue 24](../plans/2026-12-03-issue-24-configurable-nesting-limit.md). **Branch:** `feature/24-configurable-nesting-limit`, cut from `develop` at f631cd3. **Spec:** [depth limit and dependency injection](../specs/2026-12-03-depth-limit-and-dependency-injection-design.md), approved 2026-12-03 and committed in 6343c34.

The suite had 120 tests before the work, and the library built with 0 warnings.

## Task 1: `MappingConfiguration.MaxDepth`, NL-01 and NL-02 (b1b267c)

- **Failing build.** The new tests didn't compile (CS1061 and CS0117), because `MappingConfiguration` had no `MaxDepth`.
- **The change:**
  - `MaxDepth` defaults to 10. Its setter throws `ArgumentOutOfRangeException` outside 1 to 256.
  - `CreateMapper()` passes it to `ObjectMapper`, whose `MAX_DEPTH` constant became a field.
- **The new tests:**
  - the default;
  - a graph of exactly `MaxDepth` levels, and one level more, at 1, 32 and 256;
  - values out of range;
  - a mapper keeping its limit;
  - a list not counting as a level;
  - a 256-level tree through lists on a thread with a 1 MB stack.
- **Result:** 0 warnings, and the suite passes (134).

## Task 2: The exception says how to raise the limit, NL-03 (5f9ec14)

- **Failing test.** `The_exception_message_names_the_pair_and_the_likely_cause` was updated to the NL-03 message and failed on the old one.
- **The change:** the message ends with "If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).", and the exception's summary names `MaxDepth`.
- **Result:** 0 warnings, and the suite passes (134).

## Rulings

- **Task 1, the constant names:** the plan named them `DefaultMaxDepth` and `MaxDepthCeiling`. They are `DEFAULT_MAX_DEPTH` and `MAX_DEPTH_CEILING`, matching the codebase's one existing constant, `MAX_DEPTH`. Cost if wrong: none, because they are internal.

## Left for the release branch

- **NL-04, the README,** changes on `release/v0.3.0`, where the README is edited.
