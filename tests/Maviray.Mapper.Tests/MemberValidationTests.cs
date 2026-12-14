using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary><c>AssertConfigurationIsValid</c> reports a <c>ForMember</c> whose member the map can't set.</summary>
public class MemberValidationTests
{
    private class Src { public string? City { get; set; } }

    private static string Invalid(string line) => "Mapping configuration is invalid:" + Environment.NewLine + line;

    private class UnsettableDest
    {
        public string? Town { get; }
#pragma warning disable CA1051, CS0649 // A public field that the mapper never sets is the case under test.
        public string? Code;
#pragma warning restore CA1051, CS0649
    }

    private sealed class UnsettableProfile : MappingProfile
    {
        public UnsettableProfile() => CreateMap<Src, UnsettableDest>()
            .ForMember(d => d.Town, o => o.MapFrom(s => s.City))
            .ForMember(d => d.Code, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_ForMember_on_a_get_only_property_and_a_field()
    {
        var act = () => new MappingConfiguration(new UnsettableProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> UnsettableDest: ForMember names members the map can't set [Town, Code]"));
    }

    private class EntityBase { public int Id { get; private set; } }
    private class Entity : EntityBase { }

    private sealed class BasePrivateSetterProfile : MappingProfile
    {
        public BasePrivateSetterProfile() => CreateMap<Src, Entity>().ForMember(d => d.Id, o => o.MapFrom(s => 5));
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_ForMember_whose_setter_is_private_to_a_base_class()
    {
        var act = () => new MappingConfiguration(new BasePrivateSetterProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> Entity: ForMember names members the map can't set [Id]"));
    }

    private class TownDest
    {
        public TownDest(string? town) => Town = town;

        public string? Town { get; }
    }

    private class ConstructedDest
    {
        public ConstructedDest(string? town) => Town = town;

        public string? Town { get; }
    }

    private sealed class ConstructUsingProfile : MappingProfile
    {
        public ConstructUsingProfile() => CreateMap<Src, ConstructedDest>()
            .ForMember(d => d.Town, o => o.MapFrom(s => s.City))
            .ConstructUsing(s => new ConstructedDest("x"));
    }

    [Fact]
    public void AssertConfigurationIsValid_reports_ForMember_on_a_get_only_property_with_ConstructUsing()
    {
        var act = () => new MappingConfiguration(new ConstructUsingProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> ConstructedDest: ForMember names members the map can't set [Town]"));
    }

    private sealed class ConstructorParameterProfile : MappingProfile
    {
        public ConstructorParameterProfile()
            => CreateMap<Src, TownDest>().ForMember(d => d.Town, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForMember_feeding_a_constructor_parameter_is_valid()
    {
        var configuration = new MappingConfiguration(new ConstructorParameterProfile());

        configuration.AssertConfigurationIsValid();
        configuration.CreateMapper().Map<TownDest>(new Src { City = "Oslo" }).Town.Should().Be("Oslo");
    }

    private class GetOnlyDest { public string? Town { get; } }

    private sealed class IgnoredProfile : MappingProfile
    {
        public IgnoredProfile() => CreateMap<Src, GetOnlyDest>().ForMember(d => d.Town, o => o.Ignore());
    }

    [Fact]
    public void Ignored_ForMember_on_a_get_only_property_is_valid()
    {
        var act = () => new MappingConfiguration(new IgnoredProfile()).AssertConfigurationIsValid();

        act.Should().NotThrow();
    }

    private class ConvertedDest { public string? Town { get; } }

    private sealed class ConvertUsingProfile : MappingProfile
    {
        public ConvertUsingProfile() => CreateMap<Src, ConvertedDest>()
            .ForMember(d => d.Town, o => o.MapFrom(s => s.City))
            .ConvertUsing(s => new ConvertedDest());
    }

    [Fact]
    public void A_map_with_ConvertUsing_is_not_checked()
    {
        var act = () => new MappingConfiguration(new ConvertUsingProfile()).AssertConfigurationIsValid();

        act.Should().NotThrow();
    }

    private class MissingDest { public string? Missing { get; set; } }

    private sealed class UnmappedProfile : MappingProfile
    {
        public UnmappedProfile() => CreateMap<Src, MissingDest>().ForMember(d => d.Missing, o => o.Condition(s => true));
    }

    [Fact]
    public void A_member_reported_as_unmapped_is_not_reported_again()
    {
        var act = () => new MappingConfiguration(new UnmappedProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> MissingDest: unmapped destination members [Missing]"));
    }
}
