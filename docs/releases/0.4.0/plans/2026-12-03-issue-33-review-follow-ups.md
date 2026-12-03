# Issue 33: Fix the minor findings from the 0.3.0 reviews. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the nine minor findings of the #24 and #25 reviews are fixed, each changed behaviour or message pinned by a test that failed first.

**Architecture:**
- **The core:** `MappingRecursionException` picks its last sentence by whether the limit is at the ceiling, and the `MaxDepth` setter builds its message from two constants.
- **The DI package:** one private check runs before anything is registered. It looks for a non-keyed `IObjectMapper`, then a non-keyed `MappingConfiguration`. The no-profile message lists the scanned assemblies.
- **Everything else** is tests, XML docs and one workflow comment.

**Tech Stack:** .NET 10, Microsoft.Extensions.DependencyInjection 10.0.0, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Review follow-ups](../specs/2026-12-03-review-follow-ups-design.md), decisions RF-01 to RF-09.

**Before you start:**
- **Branch:** `feature/33-review-follow-ups`. Its first commit holds the design, the dated lines on NL-03 and DI-03, and the 0.4.0 index rows.
- **Suite:** 154 tests.
- **This plan:** it is in the working tree, and Task 3 commits it.
- **The README:** it changes on `release/v0.4.0`, as the design's *Tracking and release* says, not here.

## Global Constraints

- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable, XML docs. Each package keeps its dependency rule, and `LibraryAssemblyTests` and `DependencyInjectionAssemblyTests` keep passing.
- **No public API is added or removed.** Only messages, docs and the registration check change.
- **The messages are the spec's, word for word:**
  - RF-01, at `MaxDepth` 256: `If it has no cycle, it is deeper than the mapper allows: MappingConfiguration.MaxDepth is already at its highest value, 256.`
  - Below 256, NL-03's: `If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).`
  - RF-04: `A MappingConfiguration is already registered. To use it, remove that registration and pass the configuration to AddMapper instead.`
  - RF-05: `An IObjectMapper is already registered. AddMapper registers its own mapper, so call it once and remove any other IObjectMapper registration.`
  - RF-06: `None of these assemblies holds a mapping profile: {names}. To map by member names only, pass new MappingConfiguration() to AddMapper.`
  - RF-06, when every entry is null (this plan's wording, which the spec leaves to the builder): `The assemblies passed to AddMapper are all null, so they hold no mapping profile. To map by member names only, pass new MappingConfiguration() to AddMapper.`
- **Tests:** private nested fixtures, AwesomeAssertions, and sentence names. Every profile in a test assembly constructs without throwing, and is valid, unless a test arms it.
- **Commits** are signed, staged by path, and start `#33`.
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **The application registered the same `MappingConfiguration` instance it then passes to `AddMapper(configuration)`.** Expected: RF-04's exception, because the registration would otherwise appear twice. Pinned by Task 2.
2. **A failed `AddMapper`.** Expected: the collection is left exactly as it was. Pinned by Task 2.
3. **`MaxDepth` at 255.** Expected: the message still advises raising the limit, because only 256 is the ceiling. Pinned by Task 1.
4. **A keyed `MappingConfiguration`.** Expected: it doesn't block `AddMapper`, as a keyed `IObjectMapper` doesn't. Pinned by Task 2.
5. **Repeated and null assemblies in the no-profile message.** Expected: each name appears once, in the order given, and nulls are left out. Pinned by Task 2.

---

### Task 1: The nesting limit (RF-01 to RF-03)

**Files:**
- Modify: `src/Maviray.Mapper/MappingRecursionException.cs`
- Modify: `src/Maviray.Mapper/MappingConfiguration.cs`
- Test: `tests/Maviray.Mapper.Tests/NestingLimitTests.cs`

**Interfaces:**
- Produces: `internal const int MAX_DEPTH_FLOOR = 1;` on `MappingConfiguration`, beside `MAX_DEPTH_CEILING`.

- [ ] **Step 1: Write the failing tests (RF-01)**

In `NestingLimitTests`, beside `The_exception_message_names_the_pair_and_the_likely_cause`:
- `At_the_ceiling_the_message_does_not_advise_raising_the_limit`: `Mapper(256).Map<NodeDto>(Chain(257))` throws, and the message is the existing test's first two sentences with 256 as the depth, followed by RF-01's sentence.
- `Below_the_ceiling_the_message_advises_raising_the_limit`: `Mapper(255).Map<NodeDto>(Chain(256))` throws, and the message ends with `If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).`

- [ ] **Step 2: Run them**

Run: the test command, filtered with `--filter-method "*the_ceiling*"`, or the whole suite.
Expected: `At_the_ceiling…` FAILS, its message ending in `(up to 256).`. `Below_the_ceiling…` passes, because it pins today's behaviour at the boundary.

- [ ] **Step 3: Implement RF-01**

In the `MappingRecursionException` constructor, the last sentence is RF-01's when `maxDepth == MappingConfiguration.MAX_DEPTH_CEILING`, and NL-03's otherwise. Both sentences take 256 from the constant.

- [ ] **Step 4: Run the suite**

Expected: all pass, 156 tests.

- [ ] **Step 5: Pin the setter's message, then build it from the constants (RF-02)**

- **Tighten the pin:** in `MaxDepth_outside_1_to_256_throws`, the pattern becomes `"MaxDepth must be between 1 and 256.*"`. It passes as it is, and pins the text for the refactor.
- **The refactor:** add `MAX_DEPTH_FLOOR`. The setter checks `value is < MAX_DEPTH_FLOOR or > MAX_DEPTH_CEILING`, and its message is `$"MaxDepth must be between {MAX_DEPTH_FLOOR} and {MAX_DEPTH_CEILING}."`.
- **Run the suite.** Expected: all pass.

- [ ] **Step 6: Pin the default limit through lists (RF-03)**

`The_default_limit_maps_a_tree_through_lists_10_levels_deep`, using `TreeProfile` with no `MaxDepth` set:
- `Depth(mapper.Map<TreeNodeDto>(Tree(10)))` is 10;
- `mapper.Map<TreeNodeDto>(Tree(11))` throws `MappingRecursionException` whose `MaxDepth` is 10.

It passes on its first run, because it pins behaviour the mapper has. Counting a list as a level, or a different default, would make it fail.

- [ ] **Step 7: Run the suite and commit**

Expected: `0 Warning(s)`; 157 tests pass.

```bash
git add src/Maviray.Mapper/MappingRecursionException.cs src/Maviray.Mapper/MappingConfiguration.cs tests/Maviray.Mapper.Tests/NestingLimitTests.cs
git commit -m "#33 stop advising a higher limit at the ceiling" -m "RF-01 to RF-03."
```

### Task 2: The registration rules and messages (RF-04 to RF-08)

**Files:**
- Modify: `src/Maviray.Mapper.DependencyInjection/MapperServiceCollectionExtensions.cs`
- Test: `tests/Maviray.Mapper.DependencyInjection.Tests/AddMapperTests.cs`

**Interfaces:**
- Produces: `private static void ThrowIfAlreadyRegistered(IServiceCollection services)`, which replaces `ThrowIfMapperRegistered`. Both overloads call it before anything else touches the collection.

- [ ] **Step 1: Write the failing tests (RF-04 to RF-06)**

In `AddMapperTests`, each with the message checked exactly (`WithMessage` with no wildcard), except where it says otherwise:
- `AddMapper_after_another_MappingConfiguration_registration_throws`: `new ServiceCollection().AddSingleton(new MappingConfiguration())`, then `AddMapper(Scanned())`: RF-04's message.
- `AddMapper_with_a_configuration_already_registered_throws`: the application registers `configuration`, then calls `AddMapper(configuration)` with the same instance: RF-04's message.
- `A_failed_AddMapper_leaves_the_collection_as_it_was`: a collection holding a `MappingConfiguration` registration. Take `services.ToList()` before the call, call `AddMapper(Scanned())` and catch the exception. The collection then `Equal`s the snapshot.
- `A_keyed_MappingConfiguration_does_not_block_AddMapper`: `AddKeyedSingleton("other", new MappingConfiguration())`, then `AddMapper(Scanned())` succeeds, and the resolved `IObjectMapper` maps `Item` to `ItemDto`.
- `A_second_AddMapper_throws` and `AddMapper_after_another_IObjectMapper_registration_throws`: their pattern becomes RF-05's exact message. A second `AddMapper` has both services registered, so this also pins that the `IObjectMapper` check runs first.
- `The_no_profile_message_names_the_assemblies`: `AddMapper(coreLib, null!, linq, coreLib)`, where `coreLib` is `typeof(object).Assembly` and `linq` is `typeof(Enumerable).Assembly`. The message is RF-06's, with `{names}` built in the test from `GetName().Name` as `"<coreLib>, <linq>"`.
- `AddMapper_with_assemblies_that_hold_no_profile_throws`:
  - the `noProfile` case's pattern becomes `"None of these assemblies holds a mapping profile: *"`;
  - the `onlyNull` case's message is this plan's all-null message.
- The four `AddMapper_with_only_…_throws` tests: their pattern becomes `"None of these assemblies holds a mapping profile: *"`.

- [ ] **Step 2: Run them**

Expected:
- each new RF-04 test FAILS, because `AddMapper` doesn't throw yet;
- the keyed test passes;
- the RF-05 and RF-06 tests FAIL on the message.

- [ ] **Step 3: Implement RF-04 to RF-06**

- **`ThrowIfAlreadyRegistered`:** non-keyed `IObjectMapper` first, with RF-05's message; then non-keyed `MappingConfiguration`, with RF-04's message.
- **The no-profile message:** built from the non-null assemblies' `GetName().Name`, distinct, in the order given, joined with `", "`. With no non-null assembly, it is the all-null message.
- **XML docs:** both overloads' `InvalidOperationException` entries say that an `IObjectMapper` or a `MappingConfiguration` is already registered without a service key.

- [ ] **Step 4: Run the suite**

Expected: all pass.

- [ ] **Step 5: Pin RF-07 and RF-08, and document RF-07**

- **The fixtures for RF-07:**
  - `private sealed class ProfileConstructorException() : Exception("A profile constructor threw.");`
  - `ThrowingWhenArmedProfile`, which throws it from its constructor only while `private static readonly AsyncLocal<bool> ThrowingProfileArmed` is true.
- **`A_profile_constructor_exception_reaches_the_caller_through_AddMapper`:** arm, call `AddMapper(Scanned())`, and reset in `finally`. Expected: `ThrowExactly<ProfileConstructorException>()`. It passes on its first run, because the core already unwraps it. Wrapping it in `TargetInvocationException` would make it fail.
- **`AddMapper_with_a_configuration_rejects_null_services`:** `((IServiceCollection)null!).AddMapper(new MappingConfiguration())` throws `ArgumentNullException` whose `ParamName` is `services`.
- **Docs:** the assemblies overload's remarks gain: "An exception thrown by a profile's constructor reaches the caller as it was thrown, as it does from `MappingConfiguration.FromAssemblies`."

- [ ] **Step 6: Run the suite and commit**

Expected: `0 Warning(s)`; 164 tests pass.

```bash
git add src/Maviray.Mapper.DependencyInjection/MapperServiceCollectionExtensions.cs tests/Maviray.Mapper.DependencyInjection.Tests/AddMapperTests.cs
git commit -m "#33 refuse a MappingConfiguration that is already registered" -m "RF-04 to RF-08."
```

### Task 3: The workflow comment, and the records (RF-09)

**Files:**
- Modify: `.github/workflows/publish-nuget.yml` (line 1)
- Create: this plan, and `docs/releases/0.4.0/execution-logs/2026-12-03-issue-33-review-follow-ups.md`
- Modify: `docs/releases/0.4.0/README.md` (the #33 row)

- [ ] **Step 1: RF-09**

Line 1 becomes `# Builds, tests and publishes the NuGet packages, Maviray.Mapper and Maviray.Mapper.DependencyInjection, to GitHub Packages.` Nothing else in the workflow changes.

Run: `git diff --numstat .github/workflows/publish-nuget.yml`
Expected: `1	1`.

- [ ] **Step 2: Commit**

`#33 name both packages in the publish workflow`

- [ ] **Step 3: The log and the index row**

- **The log:** what each task did, the RED and GREEN results, and any ruling.
- **The #33 row:** `In review, <date>`, with links to the plan and the log.
- **The index's *Layout*:** gains `plans/` and `execution-logs/`, one line each.

- [ ] **Step 4: Run the suite and commit**

Expected: 164 tests pass.

`#33 record the plan and the log`

- [ ] **Step 5: Review, push and open the pull request**

Run the whole-branch review, push, and open `#33 fix the minor findings from the 0.3.0 reviews` into `develop`, with `Refs #33`. Expected: *Build and test* passes. #33 is closed by hand after the merge.
