using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class RecursionGuardTests
{
    private class Node { public Node? Next { get; set; } }
    private class NodeDto { public NodeDto? Next { get; set; } }
    private sealed class P : MappingProfile { public P() => CreateMap<Node, NodeDto>(); }

    [Fact]
    public void Self_referential_graph_throws_MappingRecursionException_not_stack_overflow()
    {
        var a = new Node();
        var b = new Node { Next = a };
        a.Next = b;
        var mapper = new MappingConfiguration(new P()).CreateMapper();

        var act = () => mapper.Map<NodeDto>(a);

        var ex = act.Should().Throw<MappingRecursionException>().Which;
        ex.MaxDepth.Should().BeGreaterThan(0);
        ex.SourceType.Should().Be<Node>();
    }
}
