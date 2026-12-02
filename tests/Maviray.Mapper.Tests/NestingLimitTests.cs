using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>The mapper maps object graphs up to 10 levels deep, and stops with an exception beyond that.</summary>
public class NestingLimitTests
{
    private class Node { public Node? Child { get; set; } }
    private class NodeDto { public NodeDto? Child { get; set; } }

    private sealed class NodeProfile : MappingProfile
    {
        public NodeProfile() => CreateMap<Node, NodeDto>();
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new NodeProfile()).CreateMapper();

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
            "The object graph most likely contains a reference cycle, which this mapper can't map.");
    }
}
