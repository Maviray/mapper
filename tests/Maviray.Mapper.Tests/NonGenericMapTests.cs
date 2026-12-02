using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>The non-generic <c>Map</c>, for types known only at run time.</summary>
public class NonGenericMapTests
{
    private class Item { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class ItemDto { public int Id { get; set; } public string Name { get; set; } = ""; }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    [Fact]
    public void Non_generic_Map_maps_between_runtime_types()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();

        var result = mapper.Map(new Item { Id = 3, Name = "x" }, typeof(Item), typeof(ItemDto));

        var dto = result.Should().BeOfType<ItemDto>().Which;
        dto.Id.Should().Be(3);
        dto.Name.Should().Be("x");
    }
}
