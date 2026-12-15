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
    public void A_Condition_alone_gives_no_value()
    {
        var act = () => new MappingConfiguration(new UnmappedProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> MissingDest: ForMember gives no value for [Missing]"));
    }

    private sealed class EmptyOptionsProfile : MappingProfile
    {
        public EmptyOptionsProfile() => CreateMap<Src, MissingDest>().ForMember(d => d.Missing, o => { });
    }

    [Fact]
    public void Empty_options_give_no_value()
    {
        var act = () => new MappingConfiguration(new EmptyOptionsProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> MissingDest: ForMember gives no value for [Missing]"));
    }

    private class Box { public string? City { get; set; } }
    private class PathRootDest { public Box? Shipping { get; set; } }

    private sealed class PathRootConditionProfile : MappingProfile
    {
        public PathRootConditionProfile() => CreateMap<Src, PathRootDest>()
            .ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City))
            .ForMember(d => d.Shipping, o => o.Condition(s => true));
    }

    [Fact]
    public void A_Condition_alone_on_a_ForPath_root_gives_no_value()
    {
        var act = () => new MappingConfiguration(new PathRootConditionProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> PathRootDest: ForMember gives no value for [Shipping]"));
    }

    // The constructor passes null whatever the Condition says, and the ForPath then fills the member.
    private sealed record RecordPathRootDest(Box? Shipping);

    private sealed class RecordPathRootConditionProfile : MappingProfile
    {
        public RecordPathRootConditionProfile() => CreateMap<Src, RecordPathRootDest>()
            .ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City))
            .ForMember(d => d.Shipping, o => o.Condition(s => true));
    }

    [Fact]
    public void A_Condition_alone_on_a_ForPath_root_the_constructor_sets_gives_no_value()
    {
        var act = () => new MappingConfiguration(new RecordPathRootConditionProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> RecordPathRootDest: ForMember gives no value for [Shipping]"));
    }

    private class CityDest { public string? City { get; set; } }

    private sealed class SourceMemberConditionProfile : MappingProfile
    {
        public SourceMemberConditionProfile()
            => CreateMap<Src, CityDest>().ForMember(d => d.City, o => o.Condition(s => s.City != null));
    }

    [Fact]
    public void A_Condition_alone_on_a_member_the_source_has_is_valid()
    {
        var act = () => new MappingConfiguration(new SourceMemberConditionProfile()).AssertConfigurationIsValid();

        act.Should().NotThrow();
    }

    private sealed class GetOnlyConditionProfile : MappingProfile
    {
        public GetOnlyConditionProfile() => CreateMap<Src, GetOnlyDest>().ForMember(d => d.Town, o => o.Condition(s => true));
    }

    [Fact]
    public void A_Condition_alone_on_a_get_only_member_is_one_the_map_cant_set()
    {
        var act = () => new MappingConfiguration(new GetOnlyConditionProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> GetOnlyDest: ForMember names members the map can't set [Town]"));
    }

    private class TwoCtorTownDest
    {
        public TwoCtorTownDest() { }

        public TwoCtorTownDest(string? town) => Town = town;

        public string? Town { get; }
    }

    private sealed class TwoCtorProfile : MappingProfile
    {
        public TwoCtorProfile()
            => CreateMap<Src, TwoCtorTownDest>().ForMember(d => d.Town, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForMember_on_a_get_only_member_is_reported_when_the_map_uses_the_parameterless_constructor()
    {
        var act = () => new MappingConfiguration(new TwoCtorProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            Invalid("Src -> TwoCtorTownDest: ForMember names members the map can't set [Town]"));
    }

    private class AllKindsDest
    {
        public AllKindsDest(string? town, int zip)
        {
            Town = town;
            Zip = zip;
        }

        public string? Town { get; }
        public int Zip { get; }
        public string? Code { get; }
        public string? Missing { get; set; }
        public string? Note { get; set; }
    }

    private sealed class AllKindsProfile : MappingProfile
    {
        public AllKindsProfile() => CreateMap<Src, AllKindsDest>()
            .ForCtorParam("town", p => p.MapFrom(s => s.City))
            .ForCtorParam("nothere", p => p.MapFrom(s => s.City))
            .ForMember(d => d.Town, o => o.MapFrom(s => s.City))
            .ForMember(d => d.Code, o => o.MapFrom(s => s.City))
            .ForMember(d => d.Note, o => o.Condition(s => true));
    }

    [Fact]
    public void AssertConfigurationIsValid_lists_each_kind_in_order()
    {
        var act = () => new MappingConfiguration(new AllKindsProfile()).AssertConfigurationIsValid();

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Invalid(string.Join(
            Environment.NewLine,
            "Src -> AllKindsDest: unmapped destination members [Missing]",
            "Src -> AllKindsDest: ForCtorParam names no constructor parameter [nothere]",
            "Src -> AllKindsDest: ForMember names members the map can't set [Code]",
            "Src -> AllKindsDest: ForMember and ForCtorParam both configure [Town]",
            "Src -> AllKindsDest: constructor parameters with no value [zip]",
            "Src -> AllKindsDest: ForMember gives no value for [Note]")));
    }

    private sealed class BareMissingProfile : MappingProfile
    {
        public BareMissingProfile() => CreateMap<Src, MissingDest>();
    }

    [Fact]
    public void AssertConfigurationIsValid_groups_the_lines_by_kind()
    {
        var configuration = new MappingConfiguration(new UnsettableProfile(), new BareMissingProfile());

        var act = configuration.AssertConfigurationIsValid;

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(Invalid(string.Join(
            Environment.NewLine,
            "Src -> MissingDest: unmapped destination members [Missing]",
            "Src -> UnsettableDest: ForMember names members the map can't set [Town, Code]")));
    }
}
