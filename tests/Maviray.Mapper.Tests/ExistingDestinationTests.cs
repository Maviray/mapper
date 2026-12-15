using System.Collections.ObjectModel;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>Mapping onto a destination that already exists.</summary>
public class ExistingDestinationTests
{
    private class Item { public int Id { get; set; } public string Name { get; set; } = ""; }
    private class ItemDto { public int Id { get; set; } public string Name { get; set; } = ""; public string Extra { get; set; } = ""; }

    // Takes one item, and throws on any further Add.
    private sealed class OneItemCollection : Collection<int>
    {
        protected override void InsertItem(int index, int item)
        {
            if (Count == 1)
            {
                throw new InvalidOperationException("second add");
            }

            base.InsertItem(index, item);
        }
    }

    private sealed class CheckedItem
    {
        public CheckedItem(int id) => Id = id >= 0 ? id : throw new ArgumentOutOfRangeException(nameof(id));

        public int Id { get; }
    }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile() => CreateMap<Item, ItemDto>();
    }

    private static IObjectMapper Mapper() => new MappingConfiguration(new ItemProfile()).CreateMapper();

    private static List<Item> TwoItems() => [new Item { Id = 1 }, new Item { Id = 2 }];

    [Fact]
    public void Map_onto_an_existing_object_overwrites_its_members_and_returns_it()
    {
        var existing = new ItemDto { Id = 1, Name = "old", Extra = "keep" };

        var result = Mapper().Map(new Item { Id = 2, Name = "new" }, existing);

        result.Should().BeSameAs(existing);
        existing.Id.Should().Be(2);
        existing.Name.Should().Be("new");
        existing.Extra.Should().Be("keep");
    }

    [Fact]
    public void Map_of_a_null_source_onto_an_existing_object_returns_it_unchanged()
    {
        var existing = new ItemDto { Id = 1, Name = "old" };

        var result = Mapper().Map<Item?, ItemDto>(null, existing);

        result.Should().BeSameAs(existing);
        existing.Id.Should().Be(1);
        existing.Name.Should().Be("old");
    }

    [Fact]
    public void Map_onto_an_existing_list_fills_it()
    {
        var existing = new List<ItemDto> { new() { Id = 99 } };

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().BeSameAs(existing);
        existing.Select(item => item.Id).Should().Equal(1, 2);
    }

    [Fact]
    public void Map_onto_an_existing_array_returns_a_new_array()
    {
        var existing = new ItemDto[1];

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().NotBeSameAs(existing);
        result.Select(item => item.Id).Should().Equal(1, 2);
        existing[0].Should().BeNull();
    }

    [Fact]
    public void Map_onto_a_read_only_collection_returns_a_new_list()
    {
        IList<ItemDto> existing = new ReadOnlyCollection<ItemDto>([new ItemDto { Id = 99 }]);

        var result = Mapper().Map(TwoItems(), existing);

        result.Should().NotBeSameAs(existing);
        result.Select(item => item.Id).Should().Equal(1, 2);
        existing.Single().Id.Should().Be(99);
    }

    [Fact]
    public void Map_onto_an_existing_list_leaves_it_unchanged_when_an_element_fails_to_map()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var existing = new List<CheckedItem> { new(1) };

        var act = () => mapper.Map(new List<Item> { new() { Id = 2 }, new() { Id = -1 } }, existing);

        act.Should().Throw<ArgumentOutOfRangeException>();
        existing.Should().ContainSingle().Which.Id.Should().Be(1);
    }

    [Fact]
    public void Map_onto_an_existing_collection_whose_Add_throws_leaves_it_cleared_and_partly_filled()
    {
        var mapper = new MappingConfiguration().CreateMapper();
        var existing = new OneItemCollection { 7 };

        var act = () => mapper.Map(new List<int> { 1, 2 }, existing);

        act.Should().Throw<InvalidOperationException>().WithMessage("second add");
        existing.Should().Equal(1);
    }

    private class TownSrc
    {
        public string? Town { get; set; } = "fromTown";
        public string? City { get; set; } = "fromCity";
    }

    private class TownEntity
    {
        public TownEntity(string? town) => Town = town;

        public string? Town { get; set; }
    }

    private sealed class TownEntityProfile : MappingProfile
    {
        public TownEntityProfile() => CreateMap<TownSrc, TownEntity>();
    }

    [Fact]
    public void Map_onto_an_existing_object_writes_a_member_its_constructor_would_set()
    {
        var existing = new TownEntity("old");

        new MappingConfiguration(new TownEntityProfile()).CreateMapper().Map(new TownSrc(), existing);

        existing.Town.Should().Be("fromTown");
    }

    private sealed class TownCtorParamProfile : MappingProfile
    {
        public TownCtorParamProfile()
            => CreateMap<TownSrc, TownEntity>().ForCtorParam("town", o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_onto_an_existing_object_writes_the_ForCtorParam_value()
    {
        var existing = new TownEntity("old");

        new MappingConfiguration(new TownCtorParamProfile()).CreateMapper().Map(new TownSrc(), existing);

        existing.Town.Should().Be("fromCity");
    }

    private sealed class TownMapFromProfile : MappingProfile
    {
        public TownMapFromProfile()
            => CreateMap<TownSrc, TownEntity>().ForMember(d => d.Town, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_onto_an_existing_object_writes_the_ForMember_MapFrom_value()
    {
        var existing = new TownEntity("old");

        new MappingConfiguration(new TownMapFromProfile()).CreateMapper().Map(new TownSrc(), existing);

        existing.Town.Should().Be("fromCity");
    }

    private class CountSrc { public int Count { get; set; } = 5; }

    private class CountEntity
    {
        public CountEntity(long count) => Count = count;

        public long Count { get; set; }
    }

    private sealed class CountProfile : MappingProfile
    {
        public CountProfile() => CreateMap<CountSrc, CountEntity>();
    }

    [Fact]
    public void Map_onto_an_existing_object_converts_the_value_to_the_member_type()
    {
        var existing = new CountEntity(1);

        new MappingConfiguration(new CountProfile()).CreateMapper().Map(new CountSrc(), existing);

        existing.Count.Should().Be(5L);
    }

    private sealed record TownRecord(string? Town);

    private sealed class TownRecordProfile : MappingProfile
    {
        public TownRecordProfile() => CreateMap<TownSrc, TownRecord>();
    }

    [Fact]
    public void Map_onto_an_existing_object_writes_the_members_of_a_record()
    {
        var existing = new TownRecord("old");

        new MappingConfiguration(new TownRecordProfile()).CreateMapper().Map(new TownSrc(), existing);

        existing.Town.Should().Be("fromTown");
    }

    private class IdSrc { public int Id { get; set; } = 9; }

    private class IdEntity
    {
        public IdEntity(int id) => Id = id;

        public int Id { get; set; }
    }

    private sealed class IgnoredIdProfile : MappingProfile
    {
        public IgnoredIdProfile() => CreateMap<IdSrc, IdEntity>().ForMember(d => d.Id, o => o.Ignore());
    }

    [Fact]
    public void Map_onto_an_existing_object_keeps_an_ignored_Id()
    {
        var existing = new IdEntity(7);

        new MappingConfiguration(new IgnoredIdProfile()).CreateMapper().Map(new IdSrc(), existing);

        existing.Id.Should().Be(7);
    }

    private sealed class FalseConditionTownProfile : MappingProfile
    {
        public FalseConditionTownProfile()
            => CreateMap<TownSrc, TownEntity>().ForMember(d => d.Town, o => o.Condition(s => false));
    }

    [Fact]
    public void Map_onto_an_existing_object_keeps_a_member_whose_Condition_is_false()
    {
        var existing = new TownEntity("old");

        new MappingConfiguration(new FalseConditionTownProfile()).CreateMapper().Map(new TownSrc(), existing);

        existing.Town.Should().Be("old");
    }

    private sealed class NoTownProfile : MappingProfile
    {
        public NoTownProfile() => CreateMap<CountSrc, TownEntity>();
    }

    [Fact]
    public void Map_onto_an_existing_object_keeps_a_member_whose_parameter_gets_no_value()
    {
        var existing = new TownEntity("old");

        new MappingConfiguration(new NoTownProfile()).CreateMapper().Map(new CountSrc(), existing);

        existing.Town.Should().Be("old");
    }

    private class GetOnlyTownEntity
    {
        public GetOnlyTownEntity(string? town) => Town = town;

        public string? Town { get; }
    }

    private sealed class GetOnlyTownProfile : MappingProfile
    {
        public GetOnlyTownProfile() => CreateMap<TownSrc, GetOnlyTownEntity>();
    }

    [Fact]
    public void Map_onto_an_existing_object_keeps_a_get_only_member()
    {
        var existing = new GetOnlyTownEntity("old");

        var act = () => new MappingConfiguration(new GetOnlyTownProfile()).CreateMapper().Map(new TownSrc(), existing);

        act.Should().NotThrow();
        existing.Town.Should().Be("old");
    }

    private class CountingEntity
    {
        private string? _town;

        public CountingEntity(string? town) => _town = town;

        public string? Town
        {
            get => _town;
            set
            {
                SetterCalls++;
                _town = value;
            }
        }

        public int SetterCalls { get; private set; }
    }

    private sealed class CountingProfile : MappingProfile
    {
        public CountingProfile() => CreateMap<TownSrc, CountingEntity>();
    }

    [Fact]
    public void Map_to_a_new_object_sets_a_constructor_member_only_through_the_constructor()
    {
        var created = new MappingConfiguration(new CountingProfile()).CreateMapper().Map<CountingEntity>(new TownSrc());

        created.Town.Should().Be("fromTown");
        created.SetterCalls.Should().Be(0);
    }

    private sealed record EmailAddress(string Value);

    private class ContactDto
    {
        public string Email { get; set; } = "new@example.com";
        public string Name { get; set; } = "new";
    }

    private class Contact
    {
        public Contact(string email) => Email = new EmailAddress(email);

        public EmailAddress Email { get; private set; }

        public string Name { get; set; } = "";
    }

    private sealed class ContactProfile : MappingProfile
    {
        public ContactProfile() => CreateMap<ContactDto, Contact>();
    }

    [Fact]
    public void Map_onto_an_existing_object_keeps_a_member_whose_type_differs_from_its_parameter()
    {
        var mapper = new MappingConfiguration(new ContactProfile()).CreateMapper();
        var existing = new Contact("old@example.com") { Name = "old" };

        mapper.Map(new ContactDto(), existing);

        existing.Email.Should().Be(new EmailAddress("old@example.com"));
        existing.Name.Should().Be("new");
        mapper.Map<Contact>(new ContactDto()).Email.Should().Be(new EmailAddress("new@example.com"));
    }
}
