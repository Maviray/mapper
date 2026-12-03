# Issue 33: Fix the minor findings from the 0.3.0 reviews. Execution log

**Date:** 2026-12-03. **Plan:** [issue 33](../plans/2026-12-03-issue-33-review-follow-ups.md). **Branch:** `feature/33-review-follow-ups`, cut from `develop` at 057a20c. Its first commit (36427aa) holds the design, the dated lines on NL-03 and DI-03, and the 0.4.0 index rows.

## Task 1: The nesting limit (d4948b1)

- **RF-01:**
  - **Red:** `At_the_ceiling_the_message_does_not_advise_raising_the_limit` failed, because the message still ended "raise MappingConfiguration.MaxDepth (up to…". `Below_the_ceiling_the_message_advises_raising_the_limit` passed, pinning the boundary at 255.
  - **Green:** `MappingRecursionException` takes its last sentence from a private `HowToGoDeeper(maxDepth)`. The suite passed, with 156 tests.
- **RF-02:**
  - **The pin:** `MaxDepth_outside_1_to_256_throws` now checks `"MaxDepth must be between 1 and 256.*"`, and passed before the refactor.
  - **The refactor:** the setter uses `MAX_DEPTH_FLOOR` and `MAX_DEPTH_CEILING` for the check and the message. The suite stayed green.
- **RF-03:** `The_default_limit_maps_a_tree_through_lists_10_levels_deep` passed on its first run, as planned. The suite has 157 tests.

## Task 2: The registration rules and messages (e8a97d6)

- **Red:** 11 tests failed, each for the stated reason:
  - the three RF-04 tests: no exception was thrown;
  - the two RF-05 tests: the old message;
  - the six RF-06 tests: the old message.

  `A_keyed_MappingConfiguration_does_not_block_AddMapper` passed, as planned.
- **Ruling:** AwesomeAssertions' `WithMessage` matches case-insensitively ("the equivalent of"). So the messages the plan pins word for word are asserted with `Which.Message.Should().Be(…)`, and the prefix patterns keep `WithMessage`.
- **Green:**
  - `ThrowIfAlreadyRegistered` checks a non-keyed `IObjectMapper`, then a non-keyed `MappingConfiguration`, before anything is registered.
  - `NoProfileMessage` builds RF-06's message, or the all-null one.
  - Both overloads' `InvalidOperationException` docs name the two services.

  The suite passed, with 162 tests.
- **RF-07 and RF-08:**
  - `A_profile_constructor_exception_reaches_the_caller_through_AddMapper` and `AddMapper_with_a_configuration_rejects_null_services` passed on their first run, as planned.
  - The assemblies overload's remarks say how a profile constructor's exception reaches the caller.

  The suite has 164 tests, with 0 warnings.

## Task 3: The workflow comment and the records (fd8d976)

- **RF-09:** line 1 of `publish-nuget.yml` names both packages. The diff is one line.

## Review

A fresh reviewer read the whole branch, 057a20c..d8a463a, and found no critical or important issue.

**What it checked:**
- It built the branch (0 warnings), and ran the suite: 164 tests pass.
- With a probe outside the repository, it tried every way to register a `MappingConfiguration` or an `IObjectMapper`: an instance, a type, a factory, a scoped or transient lifetime, `TryAdd`, `Replace` and a service key. It also tried every failure path of `AddMapper`, and the recursion message at `MaxDepth` 1, 10, 255 and 256.
- It confirmed each line of the plan's Review Focus, and that no public member was added or removed.

**Left for later, as minor:**
- The rule that a failed `AddMapper` leaves the collection as it was is pinned only for the `MappingConfiguration` path. The other failure paths behave the same, as the probe showed, but no test compares the collection before and after.
- `AddMapper` registers the configuration before it creates the mapper. Creating the mapper first would make "nothing is registered on failure" hold by construction; today `CreateMapper` can't throw.
- The `MappingRecursionException` class summary advises raising the limit without saying "up to 256".

**Rulings on what the reviewer set aside:**
- These stand, because catching them would need a new feature:
  - a registration made after `AddMapper` still wins silently;
  - a configuration that only a factory can build gets RF-04's exception, because no overload takes a factory.
- These stand, because the spec fixes them:
  - RF-06's "None of these assemblies" wording, also for one assembly;
  - one name for two assemblies with the same simple name.
- These stand for other reasons:
  - **The workflow's `name:`** stays singular. Renaming it would break the instruction in `docs/versions-and-packages.md`.
  - **The README** gets RF-04 on `release/v0.4.0`, and the release pull request calls it out, because an application that registered its own `MappingConfiguration` now fails at startup.
