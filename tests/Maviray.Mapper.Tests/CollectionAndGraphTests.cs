using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class CollectionAndGraphTests
{
    private class Item { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class ItemDto { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class Order { public string Ref { get; set; } = ""; public Item Main { get; set; } = new(); public List<Item> Lines { get; set; } = new(); }
    private class OrderDto { public string Ref { get; set; } = ""; public ItemDto Main { get; set; } = new(); public List<ItemDto> Lines { get; set; } = new(); }

    private sealed class P : MappingProfile
    {
        public P()
        {
            CreateMap<Item, ItemDto>().ReverseMap();
            CreateMap<Order, OrderDto>();
        }
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new P()).CreateMapper();

    [Fact]
    public void Maps_a_list_of_items()
    {
        var result = Mapper().Map<List<ItemDto>>(new List<Item> { new() { Id = 1, Name = "a" }, new() { Id = 2, Name = "b" } });
        result.Select(i => i.Name).Should().Equal("a", "b");
    }

    [Fact]
    public void Maps_a_nested_object_graph()
    {
        var order = new Order { Ref = "R", Main = new Item { Id = 7, Name = "m" }, Lines = { new Item { Id = 1, Name = "l" } } };
        var dto = Mapper().Map<OrderDto>(order);
        dto.Ref.Should().Be("R");
        dto.Main.Id.Should().Be(7);
        dto.Lines.Should().ContainSingle().Which.Name.Should().Be("l");
    }

    [Fact]
    public void ReverseMap_maps_both_directions()
    {
        var mapper = Mapper();
        mapper.Map<ItemDto>(new Item { Id = 3, Name = "x" }).Name.Should().Be("x");
        mapper.Map<Item>(new ItemDto { Id = 4, Name = "y" }).Id.Should().Be(4);
    }
}
