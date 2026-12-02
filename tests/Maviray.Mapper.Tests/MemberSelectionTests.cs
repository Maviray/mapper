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

    private class Outer { }
    private class OuterDto { public Inner Inner { get; set; } = new(); }
    private class Inner { public string Name { get; set; } = ""; }

    // Configures in a method, not the constructor: FromAssemblies creates every profile in this assembly.
    private sealed class NestedMemberProfile : MappingProfile
    {
        public void Configure() => CreateMap<Outer, OuterDto>().ForMember(d => d.Inner.Name, o => o.MapFrom(s => "nested"));
    }

    [Fact]
    public void ForMember_rejects_a_nested_destination_member()
    {
        var act = () => new NestedMemberProfile().Configure();

        act.Should().Throw<ArgumentException>().WithMessage("*ForPath*");
    }

    private interface IHasId { int Id { get; set; } }
    private class IdTarget : IHasId { public int Id { get; set; } }

    private sealed class InterfaceHelperProfile : MappingProfile
    {
        public InterfaceHelperProfile() => SetId(CreateMap<Src, IdTarget>());

        // Constrained to an interface but not to class, so the compiler casts the parameter: d => ((IHasId)d).Id.
        private static void SetId<TSource, TDestination>(IMappingExpression<TSource, TDestination> map)
            where TDestination : IHasId
            => map.ForMember(d => d.Id, o => o.MapFrom(s => 42));
    }

    [Fact]
    public void ForMember_accepts_a_member_reached_through_a_cast_of_the_destination()
    {
        var target = new MappingConfiguration(new InterfaceHelperProfile()).CreateMapper().Map<IdTarget>(new Src());

        target.Id.Should().Be(42);
    }

    [Fact]
    public void ForMember_accepts_a_value_type_member()
    {
        var dest = new MappingConfiguration(new BoxedMemberProfile()).CreateMapper().Map<Dest>(new Src());

        dest.Count.Should().Be(3);
    }
}
