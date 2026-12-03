using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class ContextTests
{
    private class Src { public string Name { get; set; } = ""; }
    private class Dest { public string Scoped { get; set; } = ""; }

    private sealed class P : MappingProfile
    {
        public P() => CreateMap<Src, Dest>()
            .ForMember(d => d.Scoped, o => o.MapFrom((s, ctx) => (string?)ctx.Items["scope"] + ":" + s.Name));
    }

    [Fact]
    public void Items_passed_via_options_are_visible_in_the_map()
    {
        var d = new MappingConfiguration(new P()).CreateMapper()
            .Map<Dest>(new Src { Name = "n" }, opts => opts.Items["scope"] = "s1");
        d.Scoped.Should().Be("s1:n");
    }
}
