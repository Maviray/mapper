using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>What <c>ForPath</c> rejects when it is declared, because the path could never set its value.</summary>
public class PathDeclarationTests
{
    private class Src { public string? City { get; set; } }

    private class ReadOnlyBox { public string? City => null; }
    private class ReadOnlyLeafDest { public ReadOnlyBox? Shipping { get; set; } }

    private struct Point { public int X { get; set; } }
    private class PointDest { public Point Point { get; set; } }
    private class MaybePointDest { public Point? MaybePoint { get; set; } }
    private class PointHolder { public Point Point { get; set; } }
    private class NestedPointDest { public PointHolder? Shipping { get; set; } }
    private struct PointPair { public Point Point { get; set; } }
    private class PointPairDest { public PointPair Pair { get; set; } }

    private struct ReadOnlyPoint { public readonly int X => 0; }
    private class ReadOnlyPointDest { public ReadOnlyPoint Point { get; set; } }

    private class Box { public string? City { get; set; } }
    private class BoxDest { public Box? Shipping { get; set; } }

    // Configures in a method, not the constructor: FromAssemblies creates every profile in this assembly.
    private sealed class RejectedPathProfile : MappingProfile
    {
        public void ReadOnlyLeaf()
            => CreateMap<Src, ReadOnlyLeafDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));

        public void IgnoredReadOnlyLeaf()
            => CreateMap<Src, ReadOnlyLeafDest>().ForPath(d => d.Shipping!.City, o => o.Ignore());

        public void StructHoldsTheLeaf()
            => CreateMap<Src, PointDest>().ForPath(d => d.Point.X, o => o.MapFrom(s => 7));

        public void NullableStructHoldsTheLeaf()
            => CreateMap<Src, MaybePointDest>().ForPath(d => d.MaybePoint!.Value.X, o => o.MapFrom(s => 7));

        public void NestedStructHoldsTheLeaf()
            => CreateMap<Src, NestedPointDest>().ForPath(d => d.Shipping!.Point.X, o => o.MapFrom(s => 7));

        public void StructInAStructHoldsTheLeaf()
            => CreateMap<Src, PointPairDest>().ForPath(d => d.Pair.Point.X, o => o.MapFrom(s => 7));

        public void StructHoldsAReadOnlyLeaf()
            => CreateMap<Src, ReadOnlyPointDest>().ForPath(d => d.Point.X, o => o.MapFrom(s => 7));

        public void ConditionOnly()
            => CreateMap<Src, BoxDest>().ForPath(d => d.Shipping!.City, o => o.Condition(s => true));

        public void EmptyOptions()
            => CreateMap<Src, BoxDest>().ForPath(d => d.Shipping!.City, o => { });
    }

    [Fact]
    public void ForPath_rejects_a_leaf_without_a_setter()
    {
        var act = () => new RejectedPathProfile().ReadOnlyLeaf();

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be(
            "ForPath can't set City in 'd => d.Shipping.City': it has no setter. (Parameter 'destinationPath')");
        exception.ParamName.Should().Be("destinationPath");
    }

    [Fact]
    public void ForPath_rejects_a_leaf_without_a_setter_even_when_ignored()
    {
        var act = () => new RejectedPathProfile().IgnoredReadOnlyLeaf();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath can't set City in 'd => d.Shipping.City': it has no setter. (Parameter 'destinationPath')");
    }

    [Fact]
    public void ForPath_rejects_a_struct_that_holds_the_leaf()
    {
        var act = () => new RejectedPathProfile().StructHoldsTheLeaf();

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be(
            "ForPath can't set X in 'd => d.Point.X': Point is a struct, so the value would be set on a copy. " +
            "Map Point with ForMember and a map for its type instead. (Parameter 'destinationPath')");
        exception.ParamName.Should().Be("destinationPath");
    }

    [Fact]
    public void ForPath_rejects_a_nullable_struct_that_holds_the_leaf()
    {
        var act = () => new RejectedPathProfile().NullableStructHoldsTheLeaf();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath can't set X in 'd => d.MaybePoint.Value.X': Value is a struct, so the value would be set on a copy. " +
            "Map MaybePoint with ForMember and a map for its type instead. (Parameter 'destinationPath')");
    }

    [Fact]
    public void ForPath_advises_ForPath_for_a_nested_struct_that_holds_the_leaf()
    {
        var act = () => new RejectedPathProfile().NestedStructHoldsTheLeaf();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath can't set X in 'd => d.Shipping.Point.X': Point is a struct, so the value would be set on a copy. " +
            "Map Shipping.Point with ForPath and a map for its type instead. (Parameter 'destinationPath')");
    }

    // Point is reached as a copy of Pair, so only Pair, which the destination holds, can be mapped.
    [Fact]
    public void ForPath_names_the_outermost_struct_that_holds_the_leaf()
    {
        var act = () => new RejectedPathProfile().StructInAStructHoldsTheLeaf();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath can't set X in 'd => d.Pair.Point.X': Point is a struct, so the value would be set on a copy. " +
            "Map Pair with ForMember and a map for its type instead. (Parameter 'destinationPath')");
    }

    private class SrcWithPoint { public SrcPoint? Point { get; set; } }
    private class SrcPoint { public int X { get; set; } }

    private sealed class WholeNestedStructProfile : MappingProfile
    {
        public WholeNestedStructProfile()
        {
            CreateMap<SrcPoint, Point>();
            CreateMap<SrcWithPoint, NestedPointDest>().ForPath(d => d.Shipping!.Point, o => o.MapFrom(s => s.Point));
        }
    }

    [Fact]
    public void ForPath_maps_a_nested_struct_as_a_whole_as_its_message_advises()
    {
        var mapper = new MappingConfiguration(new WholeNestedStructProfile()).CreateMapper();

        mapper.Map<NestedPointDest>(new SrcWithPoint { Point = new SrcPoint { X = 7 } }).Shipping!.Point.X.Should().Be(7);
    }

    [Fact]
    public void ForPath_reports_the_struct_before_a_missing_setter()
    {
        var act = () => new RejectedPathProfile().StructHoldsAReadOnlyLeaf();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath can't set X in 'd => d.Point.X': Point is a struct, so the value would be set on a copy. " +
            "Map Point with ForMember and a map for its type instead. (Parameter 'destinationPath')");
    }

    [Fact]
    public void ForPath_rejects_options_without_MapFrom_or_Ignore()
    {
        var act = () => new RejectedPathProfile().ConditionOnly();

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be(
            "ForPath 'd => d.Shipping.City' needs MapFrom or Ignore. (Parameter 'pathOptions')");
        exception.ParamName.Should().Be("pathOptions");
    }

    [Fact]
    public void ForPath_rejects_empty_options()
    {
        var act = () => new RejectedPathProfile().EmptyOptions();

        act.Should().Throw<ArgumentException>().Which.Message.Should().Be(
            "ForPath 'd => d.Shipping.City' needs MapFrom or Ignore. (Parameter 'pathOptions')");
    }

    private class SetterBox
    {
        public string? PrivateCity { get; private set; }
        public string? InitCity { get; init; }
    }

    private class SetterDest { public SetterBox? Shipping { get; set; } }

    private sealed class SetterProfile : MappingProfile
    {
        public SetterProfile() => CreateMap<Src, SetterDest>()
            .ForPath(d => d.Shipping!.PrivateCity, o => o.MapFrom(s => s.City))
            .ForPath(d => d.Shipping!.InitCity, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForPath_accepts_private_and_init_leaf_setters()
    {
        var mapper = new MappingConfiguration(new SetterProfile()).CreateMapper();

        var dest = mapper.Map<SetterDest>(new Src { City = "Oslo" });

        dest.Shipping!.PrivateCity.Should().Be("Oslo");
        dest.Shipping.InitCity.Should().Be("Oslo");
    }

    private class BaseBox { public string? City { get; private set; } }
    private class DerivedBox : BaseBox { }
    private class DerivedBoxDest { public DerivedBox? Shipping { get; set; } }

    private sealed class BasePrivateSetterProfile : MappingProfile
    {
        public BasePrivateSetterProfile()
            => CreateMap<Src, DerivedBoxDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForPath_accepts_a_leaf_whose_private_setter_is_declared_on_a_base_class()
    {
        var mapper = new MappingConfiguration(new BasePrivateSetterProfile()).CreateMapper();

        mapper.Map<DerivedBoxDest>(new Src { City = "Oslo" }).Shipping!.City.Should().Be("Oslo");
    }

    private struct Envelope { public Box? Payload { get; set; } }
    private class EnvelopeDest { public Envelope Env { get; set; } = new Envelope { Payload = new Box() }; }

    private sealed class ThroughStructProfile : MappingProfile
    {
        public ThroughStructProfile()
            => CreateMap<Src, EnvelopeDest>().ForPath(d => d.Env.Payload!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForPath_through_a_struct_whose_next_object_exists_sets_the_value()
    {
        var mapper = new MappingConfiguration(new ThroughStructProfile()).CreateMapper();

        mapper.Map<EnvelopeDest>(new Src { City = "Oslo" }).Env.Payload!.City.Should().Be("Oslo");
    }
}
