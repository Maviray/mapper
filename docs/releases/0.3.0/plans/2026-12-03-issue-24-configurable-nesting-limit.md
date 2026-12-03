# Issue 24: Make the nesting limit configurable. Implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** an application sets the mapper's nesting limit with `MappingConfiguration.MaxDepth` (default 10, range 1 to 256), and the recursion exception says how to raise it.

**Architecture:**
- **The limit:** `MappingConfiguration` holds `MaxDepth`, validated in its setter, and passes it to `ObjectMapper`'s constructor in `CreateMapper()`.
- **The guard:** `ObjectMapper` replaces its `MAX_DEPTH` constant with that field. The guard in `ApplyMap` is otherwise unchanged.
- **The message:** `MappingRecursionException`'s message gains one sentence.

**Tech Stack:** .NET 10, xUnit v3, AwesomeAssertions 9.6.0.

**Spec:** [Depth limit and dependency injection](../specs/2026-12-03-depth-limit-and-dependency-injection-design.md), decisions NL-01 to NL-04.

**Before you start:**
- **Branch:** `feature/24-configurable-nesting-limit`, at 6343c34, which holds the approved spec, the 0.3.0 index and MP-14's dated line.
- **Suite:** 120 tests, with 0 warnings.
- **This plan:** it is in the working tree, and Task 3 commits it.
- **The README (NL-04):** it changes on `release/v0.3.0`, because the git workflow edits the README only on a release branch. This plan doesn't touch it.

## Global Constraints

- **Behaviour changes only as NL-01 to NL-03 state.** With the default of 10, every existing test still passes, except the message pin that NL-03 replaces.
- **The values:**
  - `MaxDepth` defaults to `10`;
  - the valid range is `1` to `256`, inclusive;
  - outside it, the setter throws `ArgumentOutOfRangeException`, with a message that states the range.
- **The build rules hold:** analyzers at `10.0-recommended`, warnings as errors, nullable enabled, XML docs on public members, no new package.
- **Tests:** namespace `Maviray.Mapper.Tests`, private nested fixtures, AwesomeAssertions, sentence names. Every profile in the test assembly constructs without throwing.
- **Commits** are signed, staged by path, and start `#24`. Nothing private is named (MP-08).
- **Test command:** `dotnet build -c Release`, then `dotnet test -c Release --no-build`. The build must show `0 Warning(s)`.

## Review Focus

1. **A list between levels.** Expected: a collection doesn't count as a level, so at the default of 10 a list of 10-deep chains maps (NL-02). Pinned by Task 1.
2. **Changing `MaxDepth` after `CreateMapper()`.** Expected: the existing mapper keeps its limit, and only a new mapper uses the new value. Pinned by Task 1.
3. **The smallest limit, 1.** Expected: one object maps, and an object nested inside it throws. Pinned by Task 1's theories.
4. **The ceiling on a small stack.** Expected: a 256-level tree through lists maps on a thread with a 1 MB stack, with no crash. Pinned by Task 1.

---

### Task 1: `MappingConfiguration.MaxDepth` (NL-01, NL-02)

**Files:**
- Modify `src/Maviray.Mapper/MappingConfiguration.cs` and `src/Maviray.Mapper/Internal/ObjectMapper.cs` (the constructor, the field, `ApplyMap`).
- Test: `tests/Maviray.Mapper.Tests/NestingLimitTests.cs`.

**Interfaces:**
- Produces: `public int MaxDepth { get; set; }` on `MappingConfiguration`.
  - `internal const int DefaultMaxDepth = 10;` and `internal const int MaxDepthCeiling = 256;` live on `MappingConfiguration`.
  - Task 2 uses the ceiling in the exception message.
- Produces: `internal ObjectMapper(IEnumerable<TypeMap> maps, int maxDepth)`.

- [ ] **Step 1: Write the tests** in `NestingLimitTests`.
  - **Keep** the existing tests.
  - **Add the helper** `Mapper(int maxDepth)`. It builds `new MappingConfiguration(new NodeProfile()) { MaxDepth = maxDepth }.CreateMapper()`.
  - **Add the tree fixture:** `TreeNode { List<TreeNode> Children }`, `TreeNodeDto { List<TreeNodeDto> Children }` and `TreeProfile`, which maps the pair. `Tree(int depth)` builds a chain of `depth` nodes, each the only child of the one above. `Depth(TreeNodeDto?)` counts them.

  ```csharp
  new MappingConfiguration().MaxDepth.Should().Be(10);                                    // MaxDepth_is_10_by_default

  [Theory] [InlineData(1)] [InlineData(32)] [InlineData(256)]
  Length(Mapper(maxDepth).Map<NodeDto>(Chain(maxDepth))).Should().Be(maxDepth);           // A_graph_nested_MaxDepth_levels_deep_maps

  [Theory] [InlineData(1)] [InlineData(32)] [InlineData(256)]
  ((Action)(() => Mapper(maxDepth).Map<NodeDto>(Chain(maxDepth + 1))))
      .Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(maxDepth); // A_graph_one_level_deeper_than_MaxDepth_throws

  [Theory] [InlineData(0)] [InlineData(-1)] [InlineData(257)] [InlineData(int.MaxValue)]
  ((Action)(() => new MappingConfiguration().MaxDepth = value))
      .Should().Throw<ArgumentOutOfRangeException>().WithMessage("*1*256*");              // MaxDepth_outside_1_to_256_throws

  // A_mapper_keeps_the_limit_it_was_created_with
  var configuration = new MappingConfiguration(new NodeProfile()) { MaxDepth = 32 };
  var first = configuration.CreateMapper();
  configuration.MaxDepth = 5;
  Length(first.Map<NodeDto>(Chain(32))).Should().Be(32);
  ((Action)(() => configuration.CreateMapper().Map<NodeDto>(Chain(6)))).Should().Throw<MappingRecursionException>();

  // A_list_does_not_count_as_a_level (Review Focus 1)
  Mapper().Map<List<NodeDto>>(new List<Node> { Chain(10) }).Single().Should().Match<NodeDto>(dto => Length(dto) == 10);

  // The_ceiling_is_safe_for_a_tree_through_lists_on_a_1_MB_stack (Review Focus 4)
  // Map Tree(256) with MaxDepth 256 on new Thread(..., maxStackSize: 1024 * 1024). Catch any exception inside the
  // thread into a local, because an exception left unhandled on a thread ends the test host. After Join, assert
  // that the local is null and Depth(result) is 256. A stack overflow can't be caught: if the ceiling were unsafe,
  // the test run would crash, which is the failure this test exists to show.
  ```
- [ ] **Step 2: Build.** Expected: the build fails with CS0117 or CS1061, because `MappingConfiguration` doesn't contain `MaxDepth`. That is RED for a missing API.
- [ ] **Step 3: Implement.**
  - **`MappingConfiguration`:**
    - a private `_maxDepth` field, starting at `DefaultMaxDepth`;
    - the `MaxDepth` property. The setter throws `ArgumentOutOfRangeException(nameof(value), value, "MaxDepth must be between 1 and 256.")` outside the range.
  - **The XML docs of `MaxDepth`** state:
    - the default;
    - the range;
    - that the guard turns a reference cycle into a `MappingRecursionException` instead of a stack overflow;
    - that 256 keeps a safe margin on a 1 MB stack;
    - that `CreateMapper()` reads the value, so a mapper keeps the limit it was created with.
  - **`CreateMapper()`** returns `new ObjectMapper(_maps, _maxDepth)`.
  - **`ObjectMapper`:**
    - the `MAX_DEPTH` constant becomes a `readonly int _maxDepth` field, set from the constructor, and keeps the constant's comment;
    - `ApplyMap` uses the field in its check and in `new MappingRecursionException(...)`.
- [ ] **Step 4: Run all.** Expected: `0 Warning(s)`, and PASS, 134. That is 120 plus 14: one fact, 3 + 3 + 4 theory rows, and three more facts.
- [ ] **Step 5: Commit.** `#24 make the nesting limit configurable`

### Task 2: The exception says how to raise the limit (NL-03)

**Files:**
- Modify `src/Maviray.Mapper/MappingRecursionException.cs` (the message, and the summary).
- Test: `tests/Maviray.Mapper.Tests/NestingLimitTests.cs`, which has the existing message test.

**Interfaces:** consumes `MappingConfiguration.MaxDepthCeiling` from Task 1.

- [ ] **Step 1: Update the test** `The_exception_message_names_the_pair_and_the_likely_cause` to expect the NL-03 message:

  ```csharp
  $"Mapping exceeded the maximum recursion depth of 10 while mapping '{exception.SourceType}' to '{exception.DestinationType}'. " +
  "The object graph most likely contains a reference cycle, which this mapper can't map. " +
  "If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256)."
  ```

  Also update the class summary of `NestingLimitTests` to "up to `MaxDepth` levels deep, 10 by default".
- [ ] **Step 2: Run.** Expected: FAIL, that test only. The message lacks the last sentence.
- [ ] **Step 3: Implement.**
  - **The message:** append `" If it has no cycle, raise MappingConfiguration.MaxDepth (up to {MappingConfiguration.MaxDepthCeiling})."` to the base message.
  - **The `<summary>`** adds that `MappingConfiguration.MaxDepth` sets the limit. Use a `<see cref>` to it.
- [ ] **Step 4: Run all.** Expected: `0 Warning(s)`, and PASS, 134.
- [ ] **Step 5: Commit.** `#24 say in the recursion exception how to raise the limit`

### Task 3: Records and the pull request

**Files:**
- Create `docs/releases/0.3.0/execution-logs/2026-12-03-issue-24-configurable-nesting-limit.md`.
- Modify `docs/releases/0.3.0/README.md`, the #24 row.
- Add this plan.

- [ ] **Step 1: Write the execution log:** the commits, the test counts, every ruling, and later the review.
- [ ] **Step 2: Update the #24 row** to "In review, 2026-12-03", with links to the plan and the log.
- [ ] **Step 3: Commit.** `#24 record the plan and the log`
- [ ] **Step 4: Final review, then push and open the PR into `develop`.**
  - **The PR body** states:
    - the new `MaxDepth`, with its default, range and ceiling rationale;
    - the message change;
    - that the README follows on the release branch.
  - **Checks:** *Build and test* must pass.
  - **After the merge:** close #24 by hand.
