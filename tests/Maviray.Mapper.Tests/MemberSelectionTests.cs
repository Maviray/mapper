using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Which destination members <c>ForMember</c> accepts.</summary>
public class MemberSelectionTests
{
    private class Src { }
    private class Dest { public int Count { get; set; } }

    private sealed class BoxedMemberProfile : MappingProfile
    {
        // The explicit object makes the compiler box d.Count in a conversion.
        public BoxedMemberProfile() => CreateMap<Src, Dest>().ForMember<object>(d => d.Count, o => o.MapFrom(s => 3));
    }

    [Fact]
    public void ForMember_accepts_a_value_type_member()
    {
        var dest = new MappingConfiguration(new BoxedMemberProfile()).CreateMapper().Map<Dest>(new Src());

        dest.Count.Should().Be(3);
    }
}
