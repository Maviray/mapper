using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>What <c>Map</c> gives for a null source.</summary>
public class NullSourceTests
{
    private class Item { public int Id { get; set; } }
    private class ItemDto { public int Id { get; set; } }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    [Fact]
    public void Map_of_a_null_source_gives_null_or_the_default()
    {
        var mapper = new MappingConfiguration(new ItemProfile()).CreateMapper();

        mapper.Map<ItemDto>(null).Should().BeNull();
        mapper.Map<Item?, ItemDto>(null).Should().BeNull();
        mapper.Map<int>(null).Should().Be(0);
    }
}
