using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Arrays as the destination and as the source.</summary>
public class ArrayMappingTests
{
    private class Item { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class ItemDto { public int Id { get; set; } public string Name { get; set; } = ""; }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new ItemProfile()).CreateMapper();

    [Fact]
    public void Maps_a_list_to_an_array()
    {
        var result = Mapper().Map<ItemDto[]>(new List<Item> { new() { Id = 1 }, new() { Id = 2 } });

        result.Select(item => item.Id).Should().Equal(1, 2);
    }

    [Fact]
    public void Maps_an_array_to_a_list()
    {
        var result = Mapper().Map<List<ItemDto>>(new[] { new Item { Id = 1 }, new Item { Id = 2 } });

        result.Select(item => item.Id).Should().Equal(1, 2);
    }
}
