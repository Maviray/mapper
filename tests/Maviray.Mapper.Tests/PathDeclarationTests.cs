using System.Linq.Expressions;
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

    private class Box
    {
        public string? City { get; set; }
        public int Zip { get; set; }
    }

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

        public void Path<TDest, TMember>(Expression<Func<TDest, TMember>> path)
            => CreateMap<Src, TDest>().ForPath(path, o => o.Ignore());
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

    private class ShapeDest
    {
        public object? Loose { get; set; }
        public Box? Shipping { get; set; }
        public List<Box> Boxes { get; set; } = [];
        public Box[] BoxArray { get; set; } = [];
        public int[] Items { get; set; } = [];
#pragma warning disable CA1051, CS0649 // A public field on the path is the case under test.
        public Box? ShippingField;
#pragma warning restore CA1051, CS0649
        public Box GetShipping() => Shipping ?? new Box();
    }

    private static class StaticBoxes { public static Box Box { get; } = new(); }

    private class BaseDest { }
    private class DerivedDest : BaseDest { public Box? Shipping { get; set; } }

    private static void ShouldRejectPath<TDest, TMember>(Expression<Func<TDest, TMember>> path)
    {
        var act = () => new RejectedPathProfile().Path(path);

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be(
            $"ForPath '{path}' must be a chain of properties starting at the destination, such as d => d.Shipping.City. " +
            "(Parameter 'destinationPath')");
        exception.ParamName.Should().Be("destinationPath");
    }

    [Fact]
    public void ForPath_rejects_a_cast_inside_the_path()
    {
        var act = () => new RejectedPathProfile().Path<ShapeDest, string?>(d => ((Box)d.Loose!).City);

        var exception = act.Should().Throw<ArgumentException>().Which;
        exception.Message.Should().Be(
            "ForPath 'd => Convert(d.Loose, Box).City' must be a chain of properties starting at the destination, " +
            "such as d => d.Shipping.City. (Parameter 'destinationPath')");
        exception.ParamName.Should().Be("destinationPath");
    }

    [Fact]
    public void ForPath_rejects_a_static_property()
        => ShouldRejectPath<ShapeDest, string?>(d => StaticBoxes.Box.City);

    [Fact]
    public void ForPath_rejects_a_field()
        => ShouldRejectPath<ShapeDest, string?>(d => d.ShippingField!.City);

    [Fact]
    public void ForPath_rejects_a_method_call()
        => ShouldRejectPath<ShapeDest, string?>(d => d.GetShipping().City);

    [Fact]
    public void ForPath_rejects_an_indexer()
        => ShouldRejectPath<ShapeDest, string?>(d => d.Boxes[0].City);

    [Fact]
    public void ForPath_rejects_an_array_element()
        => ShouldRejectPath<ShapeDest, string?>(d => d.BoxArray[0].City);

    [Fact]
    public void ForPath_rejects_an_array_length()
        => ShouldRejectPath<ShapeDest, int>(d => d.Items.Length);

    [Fact]
    public void ForPath_rejects_a_cast_of_the_destination_to_a_derived_type()
        => ShouldRejectPath<BaseDest, string?>(d => ((DerivedDest)d).Shipping!.City);

    [Fact]
    public void ForPath_rejects_a_captured_variable()
    {
        var other = new BoxDest();

        ShouldRejectPath<BoxDest, string?>(d => other.Shipping!.City);
    }

    private interface IHasShipping { Box Shipping { get; } }
    private class InterfaceDest : IHasShipping { public Box Shipping { get; } = new(); }
    private class BoxDestSubclass : BoxDest { }

    // The usual way to write a helper's constraint: the interface reads the member, and the class also sets it.
    private interface IHasAddress { Box? Address { get; } }
    private class AddressDest : IHasAddress { public Box? Address { get; set; } }
    private interface IHasName { string? Name { get; } }
    private class NameDest : IHasName { public string? Name { get; set; } }

    private static void MapAddressCity<T>(IMappingExpression<Src, T> map)
        where T : IHasAddress
        => map.ForPath(d => d.Address!.City, o => o.MapFrom(s => s.City));

    private static void MapAddressCityOfAClass<T>(IMappingExpression<Src, T> map)
        where T : class, IHasAddress
        => map.ForPath(d => d.Address!.City, o => o.MapFrom(s => s.City));

    private static void MapName<T>(IMappingExpression<Src, T> map)
        where T : IHasName
        => map.ForPath(d => d.Name, o => o.MapFrom(s => s.City));

    private static void MapCity<T>(IMappingExpression<Src, T> map)
        where T : IHasShipping
        => map.ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City));

    // Configures in methods, so that the profiles FromAssemblies creates hold no maps.
    private sealed class AcceptedPathProfile : MappingProfile
    {
        public AcceptedPathProfile CastToAnInterface()
        {
            CreateMap<Src, InterfaceDest>().ForPath(d => ((IHasShipping)d).Shipping.City, o => o.MapFrom(s => s.City));
            return this;
        }

        public AcceptedPathProfile AsCastToAnInterface()
        {
            CreateMap<Src, InterfaceDest>().ForPath(d => (d as IHasShipping)!.Shipping.City, o => o.MapFrom(s => s.City));
            return this;
        }

        public AcceptedPathProfile GenericHelper()
        {
            MapCity(CreateMap<Src, InterfaceDest>());
            return this;
        }

        public AcceptedPathProfile GetOnlyInterfaceMember()
        {
            MapAddressCity(CreateMap<Src, AddressDest>());
            return this;
        }

        public AcceptedPathProfile GetOnlyInterfaceMemberOfAClass()
        {
            MapAddressCityOfAClass(CreateMap<Src, AddressDest>());
            return this;
        }

        public AcceptedPathProfile GetOnlyInterfaceLeaf()
        {
            MapName(CreateMap<Src, NameDest>());
            return this;
        }

        public AcceptedPathProfile CastToABaseClass()
        {
            CreateMap<Src, BoxDestSubclass>().ForPath(d => ((BoxDest)d).Shipping!.City, o => o.MapFrom(s => s.City));
            return this;
        }

        public AcceptedPathProfile CastAroundTheBody()
        {
            CreateMap<Src, BoxDest>().ForPath<object>(d => d.Shipping!.Zip, o => o.MapFrom(s => 5));
            return this;
        }

        public AcceptedPathProfile OneProperty()
        {
            CreateMap<Src, BoxDest>().ForPath(d => d.Shipping, o => o.MapFrom(s => s));
            return this;
        }
    }

    private static IObjectMapper MapperFor(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    [Fact]
    public void ForPath_accepts_a_cast_of_the_destination_to_an_interface_it_implements()
        => MapperFor(new AcceptedPathProfile().CastToAnInterface())
            .Map<InterfaceDest>(new Src { City = "Oslo" }).Shipping.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_accepts_an_as_cast_of_the_destination()
        => MapperFor(new AcceptedPathProfile().AsCastToAnInterface())
            .Map<InterfaceDest>(new Src { City = "Oslo" }).Shipping.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_accepts_a_path_written_in_a_generic_helper()
        => MapperFor(new AcceptedPathProfile().GenericHelper())
            .Map<InterfaceDest>(new Src { City = "Oslo" }).Shipping.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_in_a_generic_helper_creates_an_object_its_interface_reads_but_the_destination_sets()
        => MapperFor(new AcceptedPathProfile().GetOnlyInterfaceMember())
            .Map<AddressDest>(new Src { City = "Oslo" }).Address!.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_in_a_generic_helper_constrained_to_a_class_creates_an_object_its_interface_reads()
        => MapperFor(new AcceptedPathProfile().GetOnlyInterfaceMemberOfAClass())
            .Map<AddressDest>(new Src { City = "Oslo" }).Address!.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_in_a_generic_helper_sets_a_member_its_interface_reads_but_the_destination_sets()
        => MapperFor(new AcceptedPathProfile().GetOnlyInterfaceLeaf())
            .Map<NameDest>(new Src { City = "Oslo" }).Name.Should().Be("Oslo");

    [Fact]
    public void ForPath_accepts_a_cast_of_the_destination_to_a_base_class()
        => MapperFor(new AcceptedPathProfile().CastToABaseClass())
            .Map<BoxDestSubclass>(new Src { City = "Oslo" }).Shipping!.City.Should().Be("Oslo");

    [Fact]
    public void ForPath_accepts_a_cast_around_the_whole_body()
        => MapperFor(new AcceptedPathProfile().CastAroundTheBody())
            .Map<BoxDest>(new Src()).Shipping!.Zip.Should().Be(5);

    [Fact]
    public void ForPath_accepts_a_path_of_one_property()
        => MapperFor(new AcceptedPathProfile().OneProperty())
            .Map<BoxDest>(new Src { City = "Oslo" }).Shipping!.City.Should().Be("Oslo");
}
