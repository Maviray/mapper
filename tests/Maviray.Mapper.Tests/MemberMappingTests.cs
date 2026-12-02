using AwesomeAssertions;
using Xunit;

namespace Maviray.Mapper.Tests;

public class MemberMappingTests
{
    private class Person { public string Name { get; set; } = ""; public int Age { get; set; } public string First { get; set; } = ""; public string Last { get; set; } = ""; }
    private class PersonDto { public string Name { get; set; } = ""; public int Age { get; set; } public string FullName { get; set; } = ""; }

    private sealed class ConventionProfile : MappingProfile
    {
        public ConventionProfile() => CreateMap<Person, PersonDto>().ForMember(d => d.FullName, o => o.Ignore());
    }

    private sealed class RemapProfile : MappingProfile
    {
        public RemapProfile() => CreateMap<Person, PersonDto>()
            .ForMember(d => d.FullName, o => o.MapFrom(s => s.First + " " + s.Last));
    }

    private sealed class IgnoreProfile : MappingProfile
    {
        public IgnoreProfile() => CreateMap<Person, PersonDto>().ForMember(d => d.Age, o => o.Ignore());
    }

    private sealed class ConditionProfile : MappingProfile
    {
        public ConditionProfile() => CreateMap<Person, PersonDto>()
            .ForMember(d => d.Age, o => o.Condition(s => s.Age >= 18));
    }

    private static IObjectMapper Mapper(MappingProfile p) => new MappingConfiguration(p).CreateMapper();

    [Fact]
    public void Maps_matching_members_by_convention()
    {
        var dto = Mapper(new ConventionProfile()).Map<PersonDto>(new Person { Name = "Ann", Age = 30 });
        dto.Name.Should().Be("Ann");
        dto.Age.Should().Be(30);
    }

    [Fact]
    public void ForMember_MapFrom_remaps_a_member()
    {
        var dto = Mapper(new RemapProfile()).Map<PersonDto>(new Person { First = "Ann", Last = "Lee" });
        dto.FullName.Should().Be("Ann Lee");
    }

    [Fact]
    public void ForMember_Ignore_skips_a_member()
    {
        var dto = Mapper(new IgnoreProfile()).Map<PersonDto>(new Person { Name = "Ann", Age = 30 });
        dto.Name.Should().Be("Ann");
        dto.Age.Should().Be(0);
    }

    [Fact]
    public void ForMember_Condition_applies_only_when_true()
    {
        var mapper = Mapper(new ConditionProfile());
        mapper.Map<PersonDto>(new Person { Age = 20 }).Age.Should().Be(20);
        mapper.Map<PersonDto>(new Person { Age = 10 }).Age.Should().Be(0);
    }
}
