using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>What <c>Map</c> does when <c>ForPath</c> meets a <c>null</c> object on its path.</summary>
public class PathCreationTests
{
    private class Src { public string? City { get; set; } }

    private class Box { public string? City { get; set; } }

    private sealed record ShippingRecord(string? City);

    private static IObjectMapper Mapper(MappingProfile profile) => new MappingConfiguration(profile).CreateMapper();

    private class GetOnlyDest { public Box? Shipping { get; } }

    private sealed class GetOnlyProfile : MappingProfile
    {
        public GetOnlyProfile()
            => CreateMap<Src, GetOnlyDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_throws_when_the_null_object_has_no_setter()
    {
        var act = () => Mapper(new GetOnlyProfile()).Map<GetOnlyDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to GetOnlyDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no setter. " +
            "Create Shipping in GetOnlyDest's constructor.");
    }

    private class RecordDest { public ShippingRecord? Shipping { get; set; } }

    private sealed class RecordProfile : MappingProfile
    {
        public RecordProfile()
            => CreateMap<Src, RecordDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    private const string RECORD_MESSAGE =
        "Can't map Src to RecordDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null, and the mapper " +
        "can't create ShippingRecord: it has no public parameterless constructor. Map Shipping with ForMember and a map " +
        "for ShippingRecord instead.";

    [Fact]
    public void Map_throws_when_the_null_object_is_a_record()
    {
        var act = () => Mapper(new RecordProfile()).Map<RecordDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(RECORD_MESSAGE);
    }

    private abstract class ShippingBase
    {
#pragma warning disable CA1012 // The public constructor is the case under test: the type still can't be created.
        public ShippingBase() { }
#pragma warning restore CA1012

        public string? City { get; set; }
    }

    private class AbstractDest { public ShippingBase? Shipping { get; set; } }

    private sealed class AbstractProfile : MappingProfile
    {
        public AbstractProfile()
            => CreateMap<Src, AbstractDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_throws_when_the_null_object_is_abstract()
    {
        var act = () => Mapper(new AbstractProfile()).Map<AbstractDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to AbstractDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null, and the mapper " +
            "can't create ShippingBase: it is abstract. Map Shipping with ForMember and a map for ShippingBase instead.");
    }

    private interface IShip { string? City { get; set; } }
    private class InterfaceDest { public IShip? Shipping { get; set; } }
    private class NullableEnvDest { public Envelope? MaybeEnv { get; set; } }
    private abstract record ShippingBaseRecord(string? City);
    private class AbstractRecordDest { public ShippingBaseRecord? Shipping { get; set; } }

    private sealed class ReasonProfile : MappingProfile
    {
        public ReasonProfile()
        {
            CreateMap<Src, InterfaceDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, NullableEnvDest>().ForPath(d => d.MaybeEnv!.Value.Payload!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, AbstractRecordDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
        }
    }

    [Fact]
    public void Map_throws_when_the_null_object_is_an_interface()
    {
        var act = () => Mapper(new ReasonProfile()).Map<InterfaceDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to InterfaceDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null, and the mapper " +
            "can't create IShip: it is an interface. Map Shipping with ForMember and a map for IShip instead.");
    }

    [Fact]
    public void Map_throws_when_the_null_object_is_a_nullable_struct()
    {
        var act = () => Mapper(new ReasonProfile()).Map<NullableEnvDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to NullableEnvDest: ForPath 'd => d.MaybeEnv.Value.Payload.City' needs MaybeEnv, which is null, " +
            "and the mapper can't create Envelope?: it is a nullable struct. Map MaybeEnv with ForMember and a map for " +
            "Envelope? instead.");
    }

    [Fact]
    public void Map_gives_the_first_reason_that_applies()
    {
        var act = () => Mapper(new ReasonProfile()).Map<AbstractRecordDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Contain(
            "can't create ShippingBaseRecord: it is abstract.");
    }

    private struct Envelope { public Box? Payload { get; set; } }
    private class EnvDest { public Envelope Env { get; set; } }

    private sealed class EnvelopeProfile : MappingProfile
    {
        public EnvelopeProfile()
            => CreateMap<Src, EnvDest>().ForPath(d => d.Env.Payload!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_throws_when_the_null_object_is_inside_a_struct_copy()
    {
        var act = () => Mapper(new EnvelopeProfile()).Map<EnvDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to EnvDest: ForPath 'd => d.Env.Payload.City' needs Payload, which is null inside a copy of the " +
            "struct Env, so an object created for it would be lost. Map Env with ForMember and a map for its type instead.");
    }

    private class Holder { public Box? Inner { get; set; } }
    private struct HolderEnvelope { public Holder? Payload { get; set; } }
    private class HolderEnvDest { public HolderEnvelope Env { get; set; } = new HolderEnvelope { Payload = new Holder() }; }

    private sealed class ThroughStructProfile : MappingProfile
    {
        public ThroughStructProfile()
            => CreateMap<Src, HolderEnvDest>().ForPath(d => d.Env.Payload!.Inner!.City, o => o.MapFrom(s => s.City));
    }

    // Payload is reached through a copy of Env, but it is the same object, so an Inner created on it is kept.
    [Fact]
    public void ForPath_creates_a_null_object_in_a_class_reached_through_a_struct()
    {
        var dest = Mapper(new ThroughStructProfile()).Map<HolderEnvDest>(new Src { City = "Oslo" });

        dest.Env.Payload!.Inner!.City.Should().Be("Oslo");
    }

    private class GetOnlyRecordDest { public ShippingRecord? Shipping { get; } }

    private sealed class GetOnlyRecordProfile : MappingProfile
    {
        public GetOnlyRecordProfile()
            => CreateMap<Src, GetOnlyRecordDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void Map_reports_the_missing_setter_first()
    {
        var act = () => Mapper(new GetOnlyRecordProfile()).Map<GetOnlyRecordDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to GetOnlyRecordDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no " +
            "setter. Create Shipping in GetOnlyRecordDest's constructor.");
    }

    [Fact]
    public void Map_onto_an_existing_destination_throws_the_same()
    {
        var act = () => Mapper(new RecordProfile()).Map(new Src { City = "Oslo" }, new RecordDest());

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(RECORD_MESSAGE);
    }

    private class ConditionalRecordDest { public ShippingRecord? Shipping { get; set; } }

    private sealed class FalseConditionProfile : MappingProfile
    {
        public FalseConditionProfile() => CreateMap<Src, ConditionalRecordDest>().ForPath(d => d.Shipping!.City, o =>
        {
            o.Condition(s => false);
            o.MapFrom(s => s.City);
        });
    }

    [Fact]
    public void A_false_Condition_skips_the_path_before_it_is_walked()
    {
        var dest = Mapper(new FalseConditionProfile()).Map<ConditionalRecordDest>(new Src { City = "Oslo" });

        dest.Shipping.Should().BeNull();
    }

    private class CreatedBoxDest { public Box Shipping { get; } = new(); }

    private sealed class CreatedBoxProfile : MappingProfile
    {
        public CreatedBoxProfile()
            => CreateMap<Src, CreatedBoxDest>().ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForPath_fills_a_get_only_object_the_destination_creates()
    {
        Mapper(new CreatedBoxProfile()).Map<CreatedBoxDest>(new Src { City = "Oslo" }).Shipping.City.Should().Be("Oslo");
    }

    private class CreatedRecordDest { public ShippingRecord Shipping { get; } = new(null); }

    private sealed class CreatedRecordProfile : MappingProfile
    {
        public CreatedRecordProfile()
            => CreateMap<Src, CreatedRecordDest>().ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City));
    }

    [Fact]
    public void ForPath_fills_a_record_the_destination_creates()
    {
        Mapper(new CreatedRecordProfile()).Map<CreatedRecordDest>(new Src { City = "Oslo" }).Shipping.City.Should().Be("Oslo");
    }

    private class GetOnlyHolder { public Box? Inner { get; } }
    private class NestedGetOnlyDest { public GetOnlyHolder? Shipping { get; set; } }

    private class GetOnlyBaseDest { public Box? Shipping { get; } }
    private class DerivedGetOnlyDest : GetOnlyBaseDest { }

    private class RecordHolder { public ShippingRecord? Address { get; set; } }
    private class NestedRecordDest { public RecordHolder? Shipping { get; set; } }

    private class EnvelopeHolder { public Envelope Env { get; set; } }
    private class NestedEnvDest { public EnvelopeHolder? Shipping { get; set; } }

    private struct EnvelopePair { public Envelope Env { get; set; } }
    private class EnvelopePairDest { public EnvelopePair Pair { get; set; } }

    // A message names the fix where it can be made: the class that declares the property, and ForPath for a nested member.
    private sealed class NestedPathProfile : MappingProfile
    {
        public NestedPathProfile()
        {
            CreateMap<Src, NestedGetOnlyDest>().ForPath(d => d.Shipping!.Inner!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, DerivedGetOnlyDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, NestedRecordDest>().ForPath(d => d.Shipping!.Address!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, NestedEnvDest>().ForPath(d => d.Shipping!.Env.Payload!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, EnvelopePairDest>().ForPath(d => d.Pair.Env.Payload!.City, o => o.MapFrom(s => s.City));
        }
    }

    [Fact]
    public void Map_names_the_class_whose_constructor_can_create_a_nested_object()
    {
        var act = () => Mapper(new NestedPathProfile()).Map<NestedGetOnlyDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to NestedGetOnlyDest: ForPath 'd => d.Shipping.Inner.City' needs Inner, which is null and has no " +
            "setter. Create Inner in GetOnlyHolder's constructor.");
    }

    // Only the class that declares a get-only property can create it.
    [Fact]
    public void Map_names_the_base_class_that_declares_the_property()
    {
        var act = () => Mapper(new NestedPathProfile()).Map<DerivedGetOnlyDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to DerivedGetOnlyDest: ForPath 'd => d.Shipping.City' needs Shipping, which is null and has no " +
            "setter. Create Shipping in GetOnlyBaseDest's constructor.");
    }

    [Fact]
    public void Map_advises_ForPath_for_a_nested_object_it_can_not_create()
    {
        var act = () => Mapper(new NestedPathProfile()).Map<NestedRecordDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to NestedRecordDest: ForPath 'd => d.Shipping.Address.City' needs Address, which is null, and the " +
            "mapper can't create ShippingRecord: it has no public parameterless constructor. Map Shipping.Address with " +
            "ForPath and a map for ShippingRecord instead.");
    }

    [Fact]
    public void Map_advises_ForPath_for_a_nested_struct()
    {
        var act = () => Mapper(new NestedPathProfile()).Map<NestedEnvDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to NestedEnvDest: ForPath 'd => d.Shipping.Env.Payload.City' needs Payload, which is null inside a " +
            "copy of the struct Env, so an object created for it would be lost. Map Shipping.Env with ForPath and a map for " +
            "its type instead.");
    }

    // Env is reached as a copy of Pair, so only Pair, which the destination holds, can be mapped.
    [Fact]
    public void Map_names_the_outermost_struct_of_a_struct_in_a_struct()
    {
        var act = () => Mapper(new NestedPathProfile()).Map<EnvelopePairDest>(new Src { City = "Oslo" });

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            "Can't map Src to EnvelopePairDest: ForPath 'd => d.Pair.Env.Payload.City' needs Payload, which is null inside a " +
            "copy of the struct Env, so an object created for it would be lost. Map Pair with ForMember and a map for its " +
            "type instead.");
    }

    private class NullBoxDest { public Box? Shipping { get; set; } }
    private class PresetBoxDest { public Box Shipping { get; set; } = new(); }

    private sealed class CreationCostProfile : MappingProfile
    {
        public CreationCostProfile()
        {
            CreateMap<Src, NullBoxDest>().ForPath(d => d.Shipping!.City, o => o.MapFrom(s => s.City));
            CreateMap<Src, PresetBoxDest>().ForPath(d => d.Shipping.City, o => o.MapFrom(s => s.City));
        }
    }

    // Creating the object is the normal case, so it costs the object and nothing more: each destination holds one Box.
    [Fact]
    public void ForPath_allocates_nothing_beyond_the_object_it_creates()
    {
        var mapper = Mapper(new CreationCostProfile());
        var src = new Src { City = "Oslo" };

        var created = BytesAllocatedBy(() => mapper.Map<NullBoxDest>(src));
        var preset = BytesAllocatedBy(() => mapper.Map<PresetBoxDest>(src));

        created.Should().Be(preset);
    }

    private const int MAPS = 100;

    // Warms up first: the runtime fills its reflection caches over the first calls, which isn't a cost per map.
    private static long BytesAllocatedBy(Func<object> map)
    {
        for (var i = 0; i < MAPS; i++)
        {
            map();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < MAPS; i++)
        {
            map();
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
