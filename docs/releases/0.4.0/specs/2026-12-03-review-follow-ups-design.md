# Review follow-ups: design

**Status:** approved, 2026-12-03. Release 0.4.0. Work item: [#33](https://github.com/Maviray/mapper/issues/33).

## Intent

The reviews of #24 (the nesting limit) and #25 (the dependency-injection package) left nine minor findings. None is a defect in what maps, but together they leave wrong advice in an error message, a silent override in `AddMapper`, two unhelpful messages, and gaps in the tests and docs. This design fixes all nine in 0.4.0.

## Goals, non-goals, anti-goals

- **Goal:** each finding fixed, and each changed behaviour or message pinned by a test that fails without the change.
- **Non-goals:** new features; a different default or range for `MaxDepth`; support for containers other than Microsoft's; a per-call limit.
- **Anti-goals:**
  - a failed `AddMapper` that leaves the service collection half-registered;
  - a message that advises something the caller can't do.

## Constraints

- The 0.3.0 rules hold: .NET 10, analyzers at `10.0-recommended` with warnings as errors, nullable, XML docs, and each package's dependency rule.
- Each behaviour or message change lands after a test that fails without it.

## Approaches: a `MappingConfiguration` the application registered itself

Today `AddMapper` registers its own `MappingConfiguration` beside the application's. The container resolves the last registration, so the application's configuration silently stops being the one it gets.

| Approach | Trade-off | Outcome |
| --- | --- | --- |
| **A. `AddMapper` throws** | Nothing is overridden silently, and the rule matches the one for `IObjectMapper`. An application that registered a configuration passes it to `AddMapper(configuration)` instead | **Chosen** by the maintainer (RF-04) |
| B. Stop registering `MappingConfiguration` | The clash can't happen, but applications can no longer resolve the configuration, which 0.3.0 let them do | Rejected |
| C. Document the override only | No code change, but the trap stays silent | Rejected |

## Decisions

**RF-01 · The recursion message at the ceiling.** When the mapper's `MaxDepth` is 256, the message no longer advises raising the limit. Its last sentence becomes:

> If it has no cycle, it is deeper than the mapper allows: MappingConfiguration.MaxDepth is already at its highest value, 256.

Below 256, the message is NL-03's, unchanged. NL-03 in the 0.3.0 spec gets a dated line that points here.

**RF-02 · The setter's message comes from the constants.** The `MaxDepth` setter builds "MaxDepth must be between 1 and 256." from the lowest value and `MAX_DEPTH_CEILING`, so the text can't drift from the check. The text doesn't change.

**RF-03 · A test pins the default limit through lists.** With `MaxDepth` left at its default, a tree whose levels pass through a `List<T>` maps 10 levels, and 11 levels throw `MappingRecursionException` with `MaxDepth` 10. It pins behaviour the mapper already has, so it passes on its first run.

**RF-04 · `AddMapper` throws when a `MappingConfiguration` is already registered.**
- **Both overloads** throw `InvalidOperationException` when the collection holds a `MappingConfiguration` registration without a service key. A keyed one doesn't count, as for `IObjectMapper`.
- **Order:** the `IObjectMapper` check runs first, so a second `AddMapper` still gets RF-05's message.
- **Nothing is registered** when either check fails.
- **The message:**

  > A MappingConfiguration is already registered. To use it, remove that registration and pass the configuration to AddMapper instead.

DI-03 in the 0.3.0 spec gets a dated line that points here.

**RF-05 · The `IObjectMapper` message covers both causes.** It replaces DI-03's "Call AddMapper once.":

> An IObjectMapper is already registered. AddMapper registers its own mapper, so call it once and remove any other IObjectMapper registration.

**RF-06 · The no-profile message names the assemblies.**

> None of these assemblies holds a mapping profile: {names}. To map by member names only, pass new MappingConfiguration() to AddMapper.

- `{names}` lists each scanned assembly's simple name, once each, in the order given, separated by commas.
- Null entries are skipped, as `FromAssemblies` skips them. When every entry is null, the message says that only nulls were passed (wording left to the builder), and it is still an `InvalidOperationException` (DI-02).

**RF-07 · `AddMapper`'s docs say what reaches the caller.** The assemblies overload documents that an exception thrown by a profile's constructor reaches the caller as thrown, as `FromAssemblies` already documents. A test pins it through `AddMapper`.

**RF-08 · A test for the null `services` check of `AddMapper(configuration)`.**

**RF-09 · The publish workflow's header comment names both packages.**

## Tracking and release

- **One work item** in the milestone v0.4.0, with a plan, a log, one pull request into `develop`, and one review of the whole branch. This design rides on its branch, with the item's row in the 0.4.0 index.
- **The release:** 0.4.0 follows the 0.3.0 flow. On `release/v0.4.0`, the README refresh updates the status and roadmap, and the getting-started paragraph says that `AddMapper` throws when an `IObjectMapper` or `MappingConfiguration` is already registered.

## Left to the builder

- Test names and fixtures; how the DI tests build a profile that throws only when armed (the `AsyncLocal` pattern already in use).
- The wording of RF-06's all-null case.
- Whether the two registration checks share a helper.
