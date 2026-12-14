using System.Reflection;
using System.Reflection.Emit;
using AwesomeAssertions;
using Microsoft.Extensions.DependencyInjection;

namespace Maviray.Mapper.DependencyInjection.Tests;

/// <summary>
/// <c>AddMapper</c> builds and checks the configuration inside the call, and registers it and the mapper as singletons.
/// </summary>
public class AddMapperTests
{
    private const string MAPPER_ALREADY_REGISTERED =
        "An IObjectMapper is already registered. AddMapper registers its own mapper, so call it once and remove any " +
        "other IObjectMapper registration.";

    private const string CONFIGURATION_ALREADY_REGISTERED =
        "A MappingConfiguration is already registered. To use it, remove that registration and pass the configuration " +
        "to AddMapper instead.";

    private const string NO_PROFILE_PREFIX = "None of these assemblies holds a mapping profile: ";

    private const string NO_PROFILE_ADVICE =
        ". To map by member names only, pass new MappingConfiguration() to AddMapper.";

    private const string ONLY_NULL_ASSEMBLIES =
        "The assemblies passed to AddMapper are all null, so they hold no mapping profile. To map by member names " +
        "only, pass new MappingConfiguration() to AddMapper.";

    // Arms InvalidWhenArmedProfile. AddMapper scans this whole assembly, so the profile adds its invalid map only for
    // the one test that arms it, in that test's own async flow.
    private static readonly AsyncLocal<bool> InvalidProfileArmed = new();

    // Arms ThrowingWhenArmedProfile in the same way.
    private static readonly AsyncLocal<bool> ThrowingProfileArmed = new();

    private class Item { public string Name { get; set; } = ""; }
    private class ItemDto { public string Label { get; set; } = ""; }
    private class BrokenDto { public string Missing { get; set; } = ""; }

    private sealed class ItemProfile : MappingProfile
    {
        public ItemProfile()
            => CreateMap<Item, ItemDto>().ForMember(d => d.Label, o => o.MapFrom(s => "item:" + s.Name));
    }

    private sealed class InvalidWhenArmedProfile : MappingProfile
    {
        public InvalidWhenArmedProfile()
        {
            if (InvalidProfileArmed.Value)
            {
                CreateMap<Item, BrokenDto>();
            }
        }
    }

    private sealed class ProfileConstructorException() : Exception("A profile constructor threw.");

    private sealed class ThrowingWhenArmedProfile : MappingProfile
    {
        public ThrowingWhenArmedProfile()
        {
            if (ThrowingProfileArmed.Value)
            {
                throw new ProfileConstructorException();
            }
        }
    }

    private class Node { public Node? Child { get; set; } }
    private class NodeDto { public NodeDto? Child { get; set; } }

    private static Assembly Scanned() => typeof(AddMapperTests).Assembly;

    private static Node Chain(int length)
    {
        Node? head = null;
        for (var i = 0; i < length; i++)
        {
            head = new Node { Child = head };
        }

        return head!;
    }

    // An in-memory assembly holding profiles that FromAssemblies skips. A real profile of each kind in this test assembly
    // would be found by every scan of it, so the kinds that AddMapper must not count are built here instead.
    private static Assembly EmitProfileAssembly(Action<ModuleBuilder> defineTypes)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName("EmittedProfiles" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.Run);
        defineTypes(assembly.DefineDynamicModule("EmittedProfiles"));
        return assembly;
    }

    private static void DefineProfile(
        ModuleBuilder module,
        string name,
        TypeAttributes extraAttributes,
        string? genericParameter = null,
        Type? constructorParameter = null)
    {
        var type = module.DefineType(name, TypeAttributes.Public | TypeAttributes.Class | extraAttributes, typeof(MappingProfile));
        if (genericParameter != null)
        {
            type.DefineGenericParameters(genericParameter);
        }

        var baseConstructor = typeof(MappingProfile).GetConstructor(
            BindingFlags.Instance | BindingFlags.NonPublic, Type.EmptyTypes)!;
        var constructor = type.DefineConstructor(
            MethodAttributes.Public,
            CallingConventions.Standard,
            constructorParameter == null ? Type.EmptyTypes : [constructorParameter]);
        var il = constructor.GetILGenerator();
        il.Emit(OpCodes.Ldarg_0);
        il.Emit(OpCodes.Call, baseConstructor);
        il.Emit(OpCodes.Ret);

        type.CreateType();
    }

    private static int Length(NodeDto? node)
    {
        var length = 0;
        for (; node != null; node = node.Child)
        {
            length++;
        }

        return length;
    }

    [Fact]
    public void AddMapper_registers_a_mapper_that_maps_with_the_profiles_it_finds()
    {
        using var provider = new ServiceCollection().AddMapper(Scanned()).BuildServiceProvider();

        var dto = provider.GetRequiredService<IObjectMapper>().Map<ItemDto>(new Item { Name = "a" });

        dto.Label.Should().Be("item:a");
    }

    [Fact]
    public void The_mapper_and_its_configuration_are_singletons()
    {
        using var provider = new ServiceCollection().AddMapper(Scanned()).BuildServiceProvider();
        using var scope = provider.CreateScope();

        var mapper = provider.GetRequiredService<IObjectMapper>();
        var configuration = provider.GetRequiredService<MappingConfiguration>();

        provider.GetRequiredService<IObjectMapper>().Should().BeSameAs(mapper);
        scope.ServiceProvider.GetRequiredService<IObjectMapper>().Should().BeSameAs(mapper);
        provider.GetRequiredService<MappingConfiguration>().Should().BeSameAs(configuration);
        scope.ServiceProvider.GetRequiredService<MappingConfiguration>().Should().BeSameAs(configuration);
    }

    [Fact]
    public void An_invalid_profile_throws_while_AddMapper_runs()
    {
        InvalidProfileArmed.Value = true;
        try
        {
            var act = () => new ServiceCollection().AddMapper(Scanned());

            act.Should().Throw<InvalidOperationException>().WithMessage("Mapping configuration is invalid*");
        }
        finally
        {
            InvalidProfileArmed.Value = false;
        }
    }

    [Fact]
    public void AddMapper_with_no_assemblies_throws()
    {
        var act = () => new ServiceCollection().AddMapper();

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddMapper_with_assemblies_that_hold_no_profile_throws()
    {
        var noProfile = () => new ServiceCollection().AddMapper(typeof(object).Assembly);
        var onlyNull = () => new ServiceCollection().AddMapper(new Assembly[] { null! });

        noProfile.Should().Throw<InvalidOperationException>().WithMessage(NO_PROFILE_PREFIX + "*");
        onlyNull.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(ONLY_NULL_ASSEMBLIES);
    }

    [Fact]
    public void AddMapper_with_only_the_abstract_MappingProfile_throws()
    {
        var act = () => new ServiceCollection().AddMapper(typeof(MappingProfile).Assembly);

        act.Should().Throw<InvalidOperationException>().WithMessage(NO_PROFILE_PREFIX + "*");
    }

    [Fact]
    public void AddMapper_with_only_an_abstract_profile_throws()
    {
        var assembly = EmitProfileAssembly(module => DefineProfile(module, "AbstractProfile", TypeAttributes.Abstract));

        var act = () => new ServiceCollection().AddMapper(assembly);

        act.Should().Throw<InvalidOperationException>().WithMessage(NO_PROFILE_PREFIX + "*");
    }

    [Fact]
    public void AddMapper_with_only_an_open_generic_profile_throws()
    {
        var assembly = EmitProfileAssembly(module => DefineProfile(module, "GenericProfile`1", 0, genericParameter: "T"));

        var act = () => new ServiceCollection().AddMapper(assembly);

        act.Should().Throw<InvalidOperationException>().WithMessage(NO_PROFILE_PREFIX + "*");
    }

    [Fact]
    public void AddMapper_with_only_a_profile_without_a_parameterless_constructor_throws()
    {
        var assembly = EmitProfileAssembly(
            module => DefineProfile(module, "ParameterizedProfile", 0, constructorParameter: typeof(int)));

        var act = () => new ServiceCollection().AddMapper(assembly);

        act.Should().Throw<InvalidOperationException>().WithMessage(NO_PROFILE_PREFIX + "*");
    }

    [Fact]
    public void AddMapper_rejects_null_arguments()
    {
        var nullServices = () => ((IServiceCollection)null!).AddMapper(Scanned());
        var nullAssemblies = () => new ServiceCollection().AddMapper((Assembly[])null!);

        nullServices.Should().Throw<ArgumentNullException>();
        nullAssemblies.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void A_second_AddMapper_throws()
    {
        var services = new ServiceCollection().AddMapper(Scanned());

        var act = () => services.AddMapper(Scanned());

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(MAPPER_ALREADY_REGISTERED);
    }

    [Fact]
    public void AddMapper_after_another_IObjectMapper_registration_throws()
    {
        var services = new ServiceCollection().AddSingleton(new MappingConfiguration().CreateMapper());

        var act = () => services.AddMapper(Scanned());

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(MAPPER_ALREADY_REGISTERED);
    }

    [Fact]
    public void A_keyed_IObjectMapper_does_not_block_AddMapper()
    {
        var services = new ServiceCollection().AddKeyedSingleton("other", new MappingConfiguration().CreateMapper());

        services.AddMapper(Scanned());
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IObjectMapper>().Map<ItemDto>(new Item { Name = "b" }).Label.Should().Be("item:b");
    }

    [Fact]
    public void AddMapper_after_another_MappingConfiguration_registration_throws()
    {
        var services = new ServiceCollection().AddSingleton(new MappingConfiguration());

        var act = () => services.AddMapper(Scanned());

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(CONFIGURATION_ALREADY_REGISTERED);
    }

    [Fact]
    public void AddMapper_with_a_configuration_already_registered_throws()
    {
        var configuration = new MappingConfiguration();
        var services = new ServiceCollection().AddSingleton(configuration);

        var act = () => services.AddMapper(configuration);

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(CONFIGURATION_ALREADY_REGISTERED);
    }

    public static TheoryData<string> FailurePaths =>
    [
        "an IObjectMapper already registered",
        "a MappingConfiguration already registered",
        "no assembly",
        "no profile in the assemblies",
        "an invalid configuration",
        "a profile constructor that throws",
    ];

    [Theory]
    [MemberData(nameof(FailurePaths))]
    public void A_failed_AddMapper_leaves_the_collection_as_it_was(string failurePath)
    {
        var services = new ServiceCollection();
        if (failurePath == "an IObjectMapper already registered")
        {
            services.AddSingleton(new MappingConfiguration().CreateMapper());
        }

        if (failurePath == "a MappingConfiguration already registered")
        {
            services.AddSingleton(new MappingConfiguration());
        }

        var before = services.ToList();
        Action act = failurePath switch
        {
            "no assembly" => () => services.AddMapper(),
            "no profile in the assemblies" => () => services.AddMapper(typeof(object).Assembly),
            _ => () => services.AddMapper(Scanned()),
        };

        InvalidProfileArmed.Value = failurePath == "an invalid configuration";
        ThrowingProfileArmed.Value = failurePath == "a profile constructor that throws";
        try
        {
            act.Should().Throw<Exception>();
        }
        finally
        {
            InvalidProfileArmed.Value = false;
            ThrowingProfileArmed.Value = false;
        }

        services.Should().Equal(before);
    }

    [Fact]
    public void A_keyed_MappingConfiguration_does_not_block_AddMapper()
    {
        var services = new ServiceCollection().AddKeyedSingleton("other", new MappingConfiguration());

        services.AddMapper(Scanned());
        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<IObjectMapper>().Map<ItemDto>(new Item { Name = "c" }).Label.Should().Be("item:c");
    }

    [Fact]
    public void The_no_profile_message_names_the_assemblies()
    {
        var coreLib = typeof(object).Assembly;
        var linq = typeof(Enumerable).Assembly;

        var act = () => new ServiceCollection().AddMapper(coreLib, null!, linq, coreLib);

        act.Should().Throw<InvalidOperationException>().Which.Message.Should().Be(
            NO_PROFILE_PREFIX + coreLib.GetName().Name + ", " + linq.GetName().Name + NO_PROFILE_ADVICE);
    }

    [Fact]
    public void AddMapper_with_a_configuration_registers_it_as_given()
    {
        MappingConfiguration configuration;
        InvalidProfileArmed.Value = true;
        try
        {
            configuration = new MappingConfiguration(new InvalidWhenArmedProfile());
        }
        finally
        {
            InvalidProfileArmed.Value = false;
        }

        var services = new ServiceCollection();
        var act = () => services.AddMapper(configuration);

        act.Should().NotThrow();
        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<MappingConfiguration>().Should().BeSameAs(configuration);
    }

    [Fact]
    public void AddMapper_with_a_configuration_uses_its_MaxDepth()
    {
        var configuration = new MappingConfiguration { MaxDepth = 32 };
        using var provider = new ServiceCollection().AddMapper(configuration).BuildServiceProvider();
        var mapper = provider.GetRequiredService<IObjectMapper>();

        var deeper = () => mapper.Map<NodeDto>(Chain(33));

        Length(mapper.Map<NodeDto>(Chain(32))).Should().Be(32);
        deeper.Should().Throw<MappingRecursionException>().Which.MaxDepth.Should().Be(32);
    }

    [Fact]
    public void Changing_MaxDepth_after_AddMapper_has_no_effect()
    {
        var configuration = new MappingConfiguration { MaxDepth = 32 };
        var services = new ServiceCollection().AddMapper(configuration);

        configuration.MaxDepth = 5;

        using var provider = services.BuildServiceProvider();
        Length(provider.GetRequiredService<IObjectMapper>().Map<NodeDto>(Chain(32))).Should().Be(32);
    }

    [Fact]
    public void AddMapper_rejects_a_null_configuration()
    {
        var act = () => new ServiceCollection().AddMapper((MappingConfiguration)null!);

        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void A_profile_constructor_exception_reaches_the_caller_through_AddMapper()
    {
        ThrowingProfileArmed.Value = true;
        try
        {
            var act = () => new ServiceCollection().AddMapper(Scanned());

            act.Should().ThrowExactly<ProfileConstructorException>();
        }
        finally
        {
            ThrowingProfileArmed.Value = false;
        }
    }

    [Fact]
    public void AddMapper_with_a_configuration_rejects_null_services()
    {
        var act = () => ((IServiceCollection)null!).AddMapper(new MappingConfiguration());

        act.Should().Throw<ArgumentNullException>().Which.ParamName.Should().Be("services");
    }
}
