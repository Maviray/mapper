using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>
/// The mapper maps object graphs up to <see cref="MappingConfiguration.MaxDepth"/> levels deep, 10 by default, and
/// stops with an exception beyond that, or when the stack runs short first.
/// </summary>
public class NestingLimitTests
{
    // The mapper that LoopProfile's converter calls back into.
    private static IObjectMapper? _loopMapper;

    private class Node { public Node? Child { get; set; } }
    private class NodeDto { public NodeDto? Child { get; set; } }

    private class Loop { public Loop? Next { get; set; } }
    private class LoopDto { public LoopDto? Next { get; set; } }

    private sealed class LoopProfile : MappingProfile
    {
        public LoopProfile()
            => CreateMap<Loop, LoopDto>().ConvertUsing(s => new LoopDto { Next = _loopMapper!.Map<LoopDto>(s.Next) });
    }

    private class TreeNode { public List<TreeNode> Children { get; set; } = []; }
    private class TreeNodeDto { public List<TreeNodeDto> Children { get; set; } = []; }

    private sealed class NodeProfile : MappingProfile
    {
        public NodeProfile() => CreateMap<Node, NodeDto>();
    }

    private sealed class TreeProfile : MappingProfile
    {
        public TreeProfile() => CreateMap<TreeNode, TreeNodeDto>();
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new NodeProfile()).CreateMapper();

    private static IObjectMapper Mapper(int maxDepth)
        => new MappingConfiguration(new NodeProfile()) { MaxDepth = maxDepth }.CreateMapper();

    private static Node Chain(int length)
    {
        Node? head = null;
        for (var i = 0; i < length; i++)
        {
            head = new Node { Child = head };
        }

        return head!;
    }

    private static int Length(NodeDto? node)
    {
        var length = 0;
        for (; node != null; node = node.Child)
        {
            length++;
        }

        return length;
    }

    // A chain of depth nodes, each the only child of the one above it.
    private static TreeNode Tree(int depth)
    {
        var node = new TreeNode();
        for (var i = 1; i < depth; i++)
        {
            node = new TreeNode { Children = [node] };
        }

        return node;
    }

    private static int Depth(TreeNodeDto? node)
    {
        var depth = 0;
        for (; node != null; node = node.Children.SingleOrDefault())
        {
            depth++;
        }

        return depth;
    }

    [Fact]
    public void A_graph_nested_10_levels_deep_maps()
    {
        var dto = Mapper().Map<NodeDto>(Chain(10));

        Length(dto).Should().Be(10);
    }

    [Fact]
    public void A_graph_nested_11_levels_deep_throws_MappingRecursionException()
    {
        var act = () => Mapper().Map<NodeDto>(Chain(11));

        act.Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(10);
    }

    [Fact]
    public void The_exception_message_names_the_pair_and_the_likely_cause()
    {
        var act = () => Mapper().Map<NodeDto>(Chain(11));

        var exception = act.Should().Throw<MappingRecursionException>().Which;
        exception.Message.Should().Be(
            $"Mapping exceeded the maximum recursion depth of 10 while mapping '{exception.SourceType}' to '{exception.DestinationType}'. " +
            "The object graph most likely contains a reference cycle, which this mapper can't map. " +
            "If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).");
    }

    [Fact]
    public void At_the_ceiling_the_message_does_not_advise_raising_the_limit()
    {
        var act = () => Mapper(256).Map<NodeDto>(Chain(257));

        var exception = act.Should().Throw<MappingRecursionException>().Which;
        exception.Message.Should().Be(
            $"Mapping exceeded the maximum recursion depth of 256 while mapping '{exception.SourceType}' to '{exception.DestinationType}'. " +
            "The object graph most likely contains a reference cycle, which this mapper can't map. " +
            "If it has no cycle, it is deeper than the mapper allows: MappingConfiguration.MaxDepth is already at its highest value, 256.");
    }

    [Fact]
    public void Below_the_ceiling_the_message_advises_raising_the_limit()
    {
        var act = () => Mapper(255).Map<NodeDto>(Chain(256));

        act.Should().Throw<MappingRecursionException>()
            .Which.Message.Should().EndWith("If it has no cycle, raise MappingConfiguration.MaxDepth (up to 256).");
    }

    [Fact]
    public void MaxDepth_is_10_by_default()
    {
        new MappingConfiguration().MaxDepth.Should().Be(10);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(32)]
    [InlineData(256)]
    public void A_graph_nested_MaxDepth_levels_deep_maps(int maxDepth)
    {
        var dto = Mapper(maxDepth).Map<NodeDto>(Chain(maxDepth));

        Length(dto).Should().Be(maxDepth);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(32)]
    [InlineData(256)]
    public void A_graph_one_level_deeper_than_MaxDepth_throws(int maxDepth)
    {
        var act = () => Mapper(maxDepth).Map<NodeDto>(Chain(maxDepth + 1));

        act.Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(maxDepth);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(257)]
    [InlineData(int.MaxValue)]
    public void MaxDepth_outside_1_to_256_throws(int value)
    {
        var configuration = new MappingConfiguration();

        var act = () => configuration.MaxDepth = value;

        act.Should().Throw<ArgumentOutOfRangeException>().WithMessage("MaxDepth must be between 1 and 256.*");
    }

    [Fact]
    public void A_mapper_keeps_the_limit_it_was_created_with()
    {
        var configuration = new MappingConfiguration(new NodeProfile()) { MaxDepth = 32 };
        var first = configuration.CreateMapper();

        configuration.MaxDepth = 5;

        Length(first.Map<NodeDto>(Chain(32))).Should().Be(32);
        var second = () => configuration.CreateMapper().Map<NodeDto>(Chain(6));
        second.Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(5);
    }

    [Fact]
    public void A_list_does_not_count_as_a_level()
    {
        var dtos = Mapper().Map<List<NodeDto>>(new List<Node> { Chain(10) });

        Length(dtos.Single()).Should().Be(10);
    }

    [Fact]
    public void The_default_limit_maps_a_tree_through_lists_10_levels_deep()
    {
        var mapper = new MappingConfiguration(new TreeProfile()).CreateMapper();

        var deeper = () => mapper.Map<TreeNodeDto>(Tree(11));

        Depth(mapper.Map<TreeNodeDto>(Tree(10))).Should().Be(10);
        deeper.Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(10);
    }

    [Fact]
    public void The_ceiling_is_safe_for_a_tree_through_lists_on_a_1_MB_stack()
    {
        var mapper = new MappingConfiguration(new TreeProfile()) { MaxDepth = 256 }.CreateMapper();
        TreeNodeDto? result = null;
        Exception? failure = null;

        // An exception left unhandled on a thread ends the test host, so it is caught here and asserted below. A stack
        // overflow can't be caught: if the ceiling were unsafe, the whole test run would crash.
        var thread = new Thread(
            () =>
            {
                try
                {
                    result = mapper.Map<TreeNodeDto>(Tree(256));
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            },
            maxStackSize: 1024 * 1024);
        thread.Start();
        thread.Join();

        failure.Should().BeNull();
        Depth(result).Should().Be(256);
    }

    [Fact]
    public void A_graph_that_runs_the_stack_short_throws_instead_of_crashing()
    {
        var mapper = new MappingConfiguration(new TreeProfile()) { MaxDepth = 256 }.CreateMapper();

        var failure = RunWithStack(256 * 1024, () => mapper.Map<TreeNodeDto>(Tree(256)));

        failure.Should().BeOfType<InsufficientExecutionStackException>();
    }

    [Fact]
    public void A_converter_that_maps_a_cycle_back_through_the_mapper_throws_instead_of_crashing()
    {
        var loop = new Loop();
        loop.Next = loop;
        _loopMapper = new MappingConfiguration(new LoopProfile()).CreateMapper();

        var failure = RunWithStack(1024 * 1024, () => _loopMapper.Map<LoopDto>(loop));

        failure.Should().BeOfType<InsufficientExecutionStackException>();
    }

    // Runs the action on a thread with the given stack size and returns what it threw. An exception left unhandled on a
    // thread ends the test host; a stack overflow can't be caught at all, so a crash means the test failed.
    private static Exception? RunWithStack(int maxStackSize, Action action)
    {
        Exception? failure = null;
        var thread = new Thread(
            () =>
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    failure = exception;
                }
            },
            maxStackSize);
        thread.Start();
        thread.Join();
        return failure;
    }
}
