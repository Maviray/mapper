using System.Collections.Immutable;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>A nullable struct destination (<c>T?</c>) maps as its struct <c>T</c> does.</summary>
public class NullableStructDestinationTests
{
    private class Point { public int X { get; set; } }
    private struct PointDto { public int X { get; set; } public string? Label { get; set; } }
    private class Shape { public Point? P { get; set; } }
    private class ShapeDto { public PointDto? P { get; set; } }
    private class Doc { public ImmutableArray<string> Tags { get; set; } }
    private class DocDto { public ImmutableArray<string>? Tags { get; set; } }
    private class Box { public PointDto Value { get; set; } }
    private enum Status { Open, Shipped }
    private class Order { public string State { get; set; } = ""; }
    private class OrderDto { public Status? State { get; set; } }

    private sealed class StatusProfile : MappingProfile
    {
        public StatusProfile()
        {
            CreateMap<string, Status>().ConvertUsing(_ => Status.Shipped);
            CreateMap<Order, OrderDto>();
        }
    }

    private sealed class PointProfile : MappingProfile
    {
        public PointProfile()
        {
            CreateMap<Point, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "p" + s.X));
            CreateMap<Shape, ShapeDto>();
        }
    }

    private sealed class NullablePairProfile : MappingProfile
    {
        public NullablePairProfile() => CreateMap<Point, PointDto?>().ConvertUsing(_ => new PointDto { X = -1 });
    }

    private interface IPointSource { int X { get; } }
    private class PointSource : IPointSource { public int X { get; set; } }

    private sealed class EmptyNullablePairProfile : MappingProfile
    {
        public EmptyNullablePairProfile()
        {
            CreateMap<Point, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "p" + s.X));
            CreateMap<Point, PointDto?>();
            CreateMap<Shape, ShapeDto>();
        }
    }

    private sealed class EmptyNullableInterfaceProfile : MappingProfile
    {
        public EmptyNullableInterfaceProfile()
        {
            CreateMap<IPointSource, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "i" + s.X));
            CreateMap<IPointSource, PointDto?>();
        }
    }

    private sealed class CtorParamNullablePairProfile : MappingProfile
    {
        public CtorParamNullablePairProfile()
        {
            CreateMap<Point, PointDto>().ForMember(d => d.Label, o => o.MapFrom(s => "p" + s.X));
            CreateMap<Point, PointDto?>().ForCtorParam("value", p => p.MapFrom(s => new PointDto { X = -2 }));
        }
    }

    private sealed class EmptyNullableWrapperProfile : MappingProfile
    {
        public EmptyNullableWrapperProfile() => CreateMap<Box, PointDto?>();
    }

    private sealed class UnwrappingProfile : MappingProfile
    {
        public UnwrappingProfile()
            => CreateMap<Box, PointDto?>().ForCtorParam("value", p => p.MapFrom(s => s.Value));
    }

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    [Fact]
    public void Map_to_a_nullable_struct_uses_the_map_for_the_struct()
    {
        var dto = Mapper(new PointProfile()).Map<PointDto?>(new Point { X = 7 });

        dto.Should().Be(new PointDto { X = 7, Label = "p7" });
    }

    [Fact]
    public void A_nullable_struct_member_is_mapped_through_the_map_for_the_struct()
    {
        var dto = Mapper(new PointProfile()).Map<ShapeDto>(new Shape { P = new Point { X = 7 } });

        dto.P.Should().Be(new PointDto { X = 7, Label = "p7" });
    }

    [Fact]
    public void Map_onto_an_existing_nullable_struct_maps_its_value()
    {
        PointDto? existing = new PointDto { X = 1, Label = "old" };

        var result = Mapper(new PointProfile()).Map(new Point { X = 7 }, existing);

        result.Should().Be(new PointDto { X = 7, Label = "p7" });
    }

    [Fact]
    public void A_map_registered_for_the_nullable_struct_itself_comes_first()
    {
        var dto = Mapper(new NullablePairProfile()).Map<PointDto?>(new Point { X = 7 });

        dto.Should().Be(new PointDto { X = -1 });
    }

    [Fact]
    public void Map_of_a_null_source_to_a_nullable_struct_is_null()
    {
        Mapper(new PointProfile()).Map<PointDto?>(null).Should().BeNull();
    }

    [Fact]
    public void A_nullable_struct_collection_member_takes_the_source_value_as_before()
    {
        var dto = Mapper(new PointProfile()).Map<DocDto>(new Doc { Tags = ["a", "b"] });

        dto.Tags.Should().NotBeNull();
        dto.Tags!.Value.Should().Equal("a", "b");
    }

    [Fact]
    public void A_converter_registered_for_an_enum_also_maps_its_nullable()
    {
        var dto = Mapper(new StatusProfile()).Map<OrderDto>(new Order { State = "Open" });

        dto.State.Should().Be(Status.Shipped);
    }

    [Fact]
    public void A_wrapper_maps_to_a_nullable_struct_as_it_maps_to_the_struct()
    {
        var mapper = Mapper(new PointProfile());
        var box = new Box { Value = new PointDto { X = 7, Label = "x" } };

        mapper.Map<PointDto?>(box).Should().Be(mapper.Map<PointDto>(box));
    }

    [Fact]
    public void A_null_nullable_struct_member_stays_null()
    {
        var dto = Mapper(new PointProfile()).Map<ShapeDto>(new Shape { P = null });

        dto.P.Should().BeNull();
    }

    [Fact]
    public void An_empty_map_for_a_nullable_struct_maps_as_the_struct()
    {
        var dto = Mapper(new EmptyNullablePairProfile()).Map<PointDto?>(new Point { X = 3 });

        dto.Should().Be(new PointDto { X = 3, Label = "p3" });
    }

    [Fact]
    public void An_empty_map_for_a_nullable_struct_member_maps_as_the_struct()
    {
        var dto = Mapper(new EmptyNullablePairProfile()).Map<ShapeDto>(new Shape { P = new Point { X = 3 } });

        dto.P.Should().Be(new PointDto { X = 3, Label = "p3" });
    }

    [Fact]
    public void An_empty_map_for_a_nullable_struct_declared_for_an_interface_maps_as_the_struct()
    {
        var dto = Mapper(new EmptyNullableInterfaceProfile()).Map<PointDto?>(new PointSource { X = 3 });

        dto.Should().Be(new PointDto { X = 3, Label = "i3" });
    }

    [Fact]
    public void A_nullable_struct_map_configured_only_with_ForCtorParam_still_comes_first()
    {
        var dto = Mapper(new CtorParamNullablePairProfile()).Map<PointDto?>(new Point { X = 3 });

        dto.Should().Be(new PointDto { X = -2 });
    }

    [Fact]
    public void An_empty_map_for_a_nullable_struct_maps_a_wrapper_source_as_the_struct_does()
    {
        var mapper = Mapper(new EmptyNullableWrapperProfile());
        var box = new Box { Value = new PointDto { X = 7, Label = "x" } };

        mapper.Map<PointDto?>(box).Should().Be(mapper.Map<PointDto>(box));
    }

    [Fact]
    public void A_nullable_struct_map_with_ForCtorParam_value_unwraps_a_wrapper_source()
    {
        var box = new Box { Value = new PointDto { X = 7, Label = "x" } };

        Mapper(new UnwrappingProfile()).Map<PointDto?>(box).Should().Be(new PointDto { X = 7, Label = "x" });
    }

    [Fact]
    public void A_nullable_enum_destination_maps_as_the_enum()
    {
        var mapper = new MappingConfiguration().CreateMapper();

        mapper.Map<Status?>(Status.Shipped).Should().Be(Status.Shipped);
        mapper.Map<Status?>("shipped").Should().Be(Status.Shipped);
        mapper.Map<Status?>(1).Should().Be(Status.Shipped);
        mapper.Map<Status?>(null).Should().BeNull();
    }

    [Fact]
    public void A_nullable_Guid_destination_maps_as_the_Guid()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var id = Guid.Parse("3f2504e0-4f89-11d3-9a0c-0305e82c3301");

        mapper.Map<Guid?>(id).Should().Be(id);
        mapper.Map<Guid?>("3f2504e0-4f89-11d3-9a0c-0305e82c3301").Should().Be(id);
        mapper.Map<Guid?>(null).Should().BeNull();
    }

    [Fact]
    public void A_nullable_DateTime_destination_maps_as_the_DateTime()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var when = new DateTime(2026, 12, 3, 10, 30, 0, DateTimeKind.Utc);

        mapper.Map<DateTime?>(when).Should().Be(when);
        mapper.Map<DateTime?>(null).Should().BeNull();
    }
}
