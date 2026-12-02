using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Per-call <c>Items</c> reach context-aware resolvers anywhere in the object graph.</summary>
public class ContextFlowTests
{
    private class Outer
    {
        public Inner Inner { get; set; } = new();
        public List<Inner> Children { get; set; } = new();
    }

    private class Inner { public string Name { get; set; } = ""; }

    private class OuterDto
    {
        public InnerDto Inner { get; set; } = new();
        public List<InnerDto> Children { get; set; } = new();
    }

    private class InnerDto { public string Scoped { get; set; } = ""; }
    private class Src { public string Name { get; set; } = ""; }
    private sealed record ScopedRecord(string Scoped);
    private class PathDest { public Nested? Nested { get; set; } }
    private class Nested { public string Leaf { get; set; } = ""; }

    private sealed class GraphProfile : MappingProfile
    {
        public GraphProfile()
        {
            CreateMap<Outer, OuterDto>();
            CreateMap<Inner, InnerDto>().ForMember(d => d.Scoped, o => o.MapFrom((s, ctx) => (string?)ctx.Items["scope"]));
        }
    }

    private sealed class CtorParamProfile : MappingProfile
    {
        public CtorParamProfile() => CreateMap<Src, ScopedRecord>()
            .ForCtorParam("Scoped", o => o.MapFrom((s, ctx) => (string?)ctx.Items["scope"]));
    }

    private sealed class PathProfile : MappingProfile
    {
        public PathProfile() => CreateMap<Src, PathDest>()
            .ForPath(d => d.Nested!.Leaf, o => o.MapFrom((s, ctx) => (string?)ctx.Items["scope"]));
    }

    private static TDestination MapInScope<TDestination>(MappingProfile profile, object source)
        => new MappingConfiguration(profile).CreateMapper().Map<TDestination>(source, opts => opts.Items["scope"] = "s1");

    [Fact]
    public void Items_reach_a_resolver_on_a_nested_object()
    {
        var dto = MapInScope<OuterDto>(new GraphProfile(), new Outer());

        dto.Inner.Scoped.Should().Be("s1");
    }

    [Fact]
    public void Items_reach_a_resolver_on_each_collection_element()
    {
        var dto = MapInScope<OuterDto>(new GraphProfile(), new Outer { Children = { new Inner(), new Inner() } });

        dto.Children.Should().HaveCount(2).And.OnlyContain(child => child.Scoped == "s1");
    }

    [Fact]
    public void ForCtorParam_MapFrom_with_context_reads_Items()
    {
        var record = MapInScope<ScopedRecord>(new CtorParamProfile(), new Src());

        record.Scoped.Should().Be("s1");
    }

    [Fact]
    public void ForPath_MapFrom_with_context_reads_Items()
    {
        var dest = MapInScope<PathDest>(new PathProfile(), new Src());

        dest.Nested!.Leaf.Should().Be("s1");
    }
}
