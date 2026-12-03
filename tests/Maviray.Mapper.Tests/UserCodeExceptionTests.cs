using System.Collections.ObjectModel;
using AwesomeAssertions;

namespace Maviray.Mapper.Tests;

/// <summary>
/// An exception thrown by the user's own code while an object is mapped reaches the caller as it was thrown, never
/// wrapped in a <see cref="System.Reflection.TargetInvocationException"/>.
/// </summary>
public class UserCodeExceptionTests
{
    // Arms TripwireProfile. FromAssemblies creates every profile in this assembly, so the profile throws only for
    // the one test that arms it, in that test's own async flow.
    private static readonly AsyncLocal<bool> TripwireArmed = new();

    private sealed class UserCodeException(string thrower) : Exception(thrower);

    private class AmountSource { public int Amount { get; set; } = 1; }

    private sealed class ValidatingRecord
    {
        public ValidatingRecord(int amount) => throw new UserCodeException(nameof(ValidatingRecord));

        public int Amount { get; }
    }

    private sealed class ThrowingDefaultConstructor
    {
        public ThrowingDefaultConstructor() => throw new UserCodeException(nameof(ThrowingDefaultConstructor));

        public int Amount { get; set; }
    }

    private struct Tripwire
    {
        public Tripwire() => throw new UserCodeException(nameof(Tripwire));
    }

    private sealed class NeedsTripwire
    {
        public NeedsTripwire(Tripwire tripwire) => Tripwire = tripwire;

        public Tripwire Tripwire { get; }
    }

    private sealed class ThrowingSetter
    {
        public int Amount { get => 0; set => throw new UserCodeException(nameof(ThrowingSetter)); }
    }

    private sealed class ThrowingGetterSource
    {
        public int Amount => throw new UserCodeException(nameof(ThrowingGetterSource));
    }

    private sealed class AmountTarget { public int Amount { get; set; } }

    private sealed class PathSource { public string City { get; set; } = "Oslo"; }
    private sealed class PathInner { public string? City { get; set; } }

    private sealed class GetterPathTarget
    {
        public PathInner Inner { get => throw new UserCodeException(nameof(GetterPathTarget)); set { } }
    }

    private sealed class ThrowingInner
    {
        public ThrowingInner() => throw new UserCodeException(nameof(ThrowingInner));

        public string? City { get; set; }
    }

    private sealed class ConstructorPathTarget { public ThrowingInner? Inner { get; set; } }

    private sealed class SetterPathTarget
    {
        public PathInner? Inner { get => null; set => throw new UserCodeException(nameof(SetterPathTarget)); }
    }

    private sealed class LeafInner
    {
        public string? City { get => null; set => throw new UserCodeException(nameof(LeafInner)); }
    }

    private sealed class LeafPathTarget { public LeafInner Inner { get; set; } = new(); }

    private sealed class PathProfile : MappingProfile
    {
        public PathProfile()
        {
            CreateMap<PathSource, GetterPathTarget>().ForPath(d => d.Inner.City, o => o.MapFrom(s => s.City));
            CreateMap<PathSource, ConstructorPathTarget>().ForPath(d => d.Inner!.City, o => o.MapFrom(s => s.City));
            CreateMap<PathSource, SetterPathTarget>().ForPath(d => d.Inner!.City, o => o.MapFrom(s => s.City));
            CreateMap<PathSource, LeafPathTarget>().ForPath(d => d.Inner.City, o => o.MapFrom(s => s.City));
        }
    }

    private sealed class ThrowingIsReadOnlyList : List<int>, ICollection<int>
    {
        bool ICollection<int>.IsReadOnly => throw new UserCodeException(nameof(ThrowingIsReadOnlyList));
    }

    private sealed class ThrowingClearCollection : Collection<int>
    {
        protected override void ClearItems() => throw new UserCodeException(nameof(ThrowingClearCollection));
    }

    private sealed class ThrowingAddCollection : Collection<int>
    {
        protected override void InsertItem(int index, int item) => throw new UserCodeException(nameof(ThrowingAddCollection));
    }

    private sealed class ThrowingConstructorCollection : Collection<int>
    {
        public ThrowingConstructorCollection() => throw new UserCodeException(nameof(ThrowingConstructorCollection));
    }

    private sealed class TripwireProfile : MappingProfile
    {
        public TripwireProfile()
        {
            if (TripwireArmed.Value)
            {
                throw new UserCodeException(nameof(TripwireProfile));
            }
        }
    }

    private class OuterSource { public MiddleSource Middle { get; set; } = new(); }
    private class MiddleSource { public AmountSource Inner { get; set; } = new(); }
    private class OuterTarget { public MiddleTarget? Middle { get; set; } }
    private class MiddleTarget { public ThrowingDefaultConstructor? Inner { get; set; } }

    private static IObjectMapper Mapper() => new MappingConfiguration().CreateMapper();

    private static IObjectMapper PathMapper() => new MappingConfiguration(new PathProfile()).CreateMapper();

    private static List<int> Numbers() => [1];

    // The exception is the user's own, and its stack trace starts where it was thrown.
    private static void ShouldThrowAsThrown(Action act, string thrower)
    {
        var exception = act.Should().Throw<UserCodeException>().WithMessage(thrower).Which;

        exception.StackTrace!.Split('\n')[0].Should().Contain(thrower);
    }

    [Fact]
    public void A_constructor_with_parameters_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => Mapper().Map<ValidatingRecord>(new AmountSource()), nameof(ValidatingRecord));

    [Fact]
    public void A_parameterless_constructor_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map<ThrowingDefaultConstructor>(new AmountSource()), nameof(ThrowingDefaultConstructor));

    [Fact]
    public void A_struct_default_from_a_throwing_constructor_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => Mapper().Map<NeedsTripwire>(new AmountSource()), nameof(Tripwire));

    [Fact]
    public void A_property_setter_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => Mapper().Map<ThrowingSetter>(new AmountSource()), nameof(ThrowingSetter));

    [Fact]
    public void A_source_getter_read_by_convention_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map<AmountTarget>(new ThrowingGetterSource()), nameof(ThrowingGetterSource));

    [Fact]
    public void A_ForPath_intermediate_getter_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => PathMapper().Map<GetterPathTarget>(new PathSource()), nameof(GetterPathTarget));

    [Fact]
    public void A_ForPath_intermediate_constructor_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => PathMapper().Map<ConstructorPathTarget>(new PathSource()), nameof(ThrowingInner));

    [Fact]
    public void A_ForPath_intermediate_setter_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => PathMapper().Map<SetterPathTarget>(new PathSource()), nameof(SetterPathTarget));

    [Fact]
    public void A_ForPath_leaf_setter_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => PathMapper().Map<LeafPathTarget>(new PathSource()), nameof(LeafInner));

    [Fact]
    public void IsReadOnly_of_an_existing_collection_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map(Numbers(), new ThrowingIsReadOnlyList()), nameof(ThrowingIsReadOnlyList));

    [Fact]
    public void Clear_of_an_existing_collection_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map(Numbers(), new ThrowingClearCollection()), nameof(ThrowingClearCollection));

    [Fact]
    public void Add_to_an_existing_collection_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map(Numbers(), new ThrowingAddCollection()), nameof(ThrowingAddCollection));

    [Fact]
    public void A_collection_constructor_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(
            () => Mapper().Map<ThrowingConstructorCollection>(Numbers()), nameof(ThrowingConstructorCollection));

    [Fact]
    public void Add_to_a_new_collection_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => Mapper().Map<ThrowingAddCollection>(Numbers()), nameof(ThrowingAddCollection));

    [Fact]
    public void A_profile_constructor_in_FromAssemblies_throws_to_the_caller_as_thrown()
    {
        TripwireArmed.Value = true;
        try
        {
            ShouldThrowAsThrown(
                () => MappingConfiguration.FromAssemblies(typeof(UserCodeExceptionTests).Assembly),
                nameof(TripwireProfile));
        }
        finally
        {
            TripwireArmed.Value = false;
        }
    }

    [Fact]
    public void An_exception_two_levels_down_the_graph_throws_to_the_caller_as_thrown()
        => ShouldThrowAsThrown(() => Mapper().Map<OuterTarget>(new OuterSource()), nameof(ThrowingDefaultConstructor));
}
