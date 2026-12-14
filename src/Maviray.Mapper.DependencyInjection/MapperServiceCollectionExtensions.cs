using System.Reflection;
using Maviray.Mapper;

// The extension methods live in Microsoft's namespace, so AddMapper appears wherever IServiceCollection does.
namespace Microsoft.Extensions.DependencyInjection;

/// <summary>Registers Maviray.Mapper in an <see cref="IServiceCollection"/>.</summary>
public static class MapperServiceCollectionExtensions
{
    private const string NO_PROFILE_ADVICE =
        "To map by member names only, pass new MappingConfiguration() to AddMapper.";

    /// <summary>
    /// Finds the mapping profiles in <paramref name="assemblies"/>, builds and checks the configuration, and registers
    /// the <see cref="MappingConfiguration"/> and its <see cref="IObjectMapper"/> as singletons.
    /// </summary>
    /// <remarks>
    /// The configuration is built and checked with <see cref="MappingConfiguration.AssertConfigurationIsValid"/> inside
    /// this call, so an invalid map fails while the application starts, not on its first request. Profiles are found as
    /// <see cref="MappingConfiguration.FromAssemblies"/> finds them. To set <see cref="MappingConfiguration.MaxDepth"/>,
    /// to pass profiles directly, or to skip the check, build the configuration yourself and call
    /// <see cref="AddMapper(IServiceCollection, MappingConfiguration)"/>. An exception thrown by a profile's constructor
    /// reaches the caller as it was thrown, as it does from <see cref="MappingConfiguration.FromAssemblies"/>.
    /// </remarks>
    /// <param name="services">The service collection to register the mapper in.</param>
    /// <param name="assemblies">The assemblies to scan for <see cref="MappingProfile"/> subclasses.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="assemblies"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="assemblies"/> is empty.</exception>
    /// <exception cref="InvalidOperationException">
    /// An <see cref="IObjectMapper"/> or a <see cref="MappingConfiguration"/> is already registered without a service
    /// key, the assemblies hold no mapping profile, or the configuration is invalid.
    /// </exception>
    public static IServiceCollection AddMapper(this IServiceCollection services, params Assembly[] assemblies)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(assemblies);

        if (assemblies.Length == 0)
        {
            throw new ArgumentException("Pass at least one assembly that holds mapping profiles.", nameof(assemblies));
        }

        ThrowIfAlreadyRegistered(services);

        var scanned = assemblies.Where(assembly => assembly != null).ToList();
        if (!scanned.SelectMany(GetLoadableTypes).Any(IsProfileType))
        {
            throw new InvalidOperationException(NoProfileMessage(scanned));
        }

        var configuration = MappingConfiguration.FromAssemblies(assemblies);
        configuration.AssertConfigurationIsValid();

        return Register(services, configuration);
    }

    /// <summary>
    /// Registers <paramref name="configuration"/>, as it is given, and its <see cref="IObjectMapper"/> as singletons.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Use this overload to set <see cref="MappingConfiguration.MaxDepth"/>, to pass profiles directly or with
    /// constructor arguments, or to skip the check. It doesn't call
    /// <see cref="MappingConfiguration.AssertConfigurationIsValid"/>; call it yourself before this method if you want the
    /// check.
    /// </para>
    /// <para>
    /// The mapper is created inside this call, so set <see cref="MappingConfiguration.MaxDepth"/> before it. A later
    /// change has no effect on the registered mapper.
    /// </para>
    /// </remarks>
    /// <param name="services">The service collection to register the mapper in.</param>
    /// <param name="configuration">The configuration to register.</param>
    /// <returns><paramref name="services"/>, for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> or <paramref name="configuration"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// An <see cref="IObjectMapper"/> or a <see cref="MappingConfiguration"/> is already registered without a service
    /// key.
    /// </exception>
    public static IServiceCollection AddMapper(this IServiceCollection services, MappingConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        ThrowIfAlreadyRegistered(services);

        return Register(services, configuration);
    }

    // The mapper is created before anything is registered, so a failure here can't leave half a registration behind.
    private static IServiceCollection Register(IServiceCollection services, MappingConfiguration configuration)
    {
        var mapper = configuration.CreateMapper();
        services.AddSingleton(configuration);
        services.AddSingleton(mapper);
        return services;
    }

    // Only a registration without a service key counts: a keyed one is the application's own business. The mapper is
    // checked first, so a second AddMapper call, which finds both services, reports the mapper (RF-05). Both checks run
    // before anything is registered, so a failed call leaves the collection as it was.
    private static void ThrowIfAlreadyRegistered(IServiceCollection services)
    {
        if (IsRegistered<IObjectMapper>(services))
        {
            throw new InvalidOperationException(
                "An IObjectMapper is already registered. AddMapper registers its own mapper, so call it once and " +
                "remove any other IObjectMapper registration.");
        }

        if (IsRegistered<MappingConfiguration>(services))
        {
            throw new InvalidOperationException(
                "A MappingConfiguration is already registered. To use it, remove that registration and pass the " +
                "configuration to AddMapper instead.");
        }
    }

    private static bool IsRegistered<TService>(IServiceCollection services)
        => services.Any(descriptor => descriptor.ServiceType == typeof(TService) && !descriptor.IsKeyedService);

    // RF-06: names each scanned assembly once, in the order given.
    private static string NoProfileMessage(List<Assembly> scanned)
    {
        if (scanned.Count == 0)
        {
            return "The assemblies passed to AddMapper are all null, so they hold no mapping profile. " + NO_PROFILE_ADVICE;
        }

        var names = string.Join(", ", scanned.Select(assembly => assembly.GetName().Name).Distinct());
        return $"None of these assemblies holds a mapping profile: {names}. {NO_PROFILE_ADVICE}";
    }

    // The rule MappingConfiguration.FromAssemblies applies. The core exposes no count of profiles, and this package
    // works with any core of its version or later, so it checks through public reflection rather than the core's
    // internals.
    private static bool IsProfileType(Type type)
        => type is { IsAbstract: false, ContainsGenericParameters: false }
            && typeof(MappingProfile).IsAssignableFrom(type)
            && type.GetConstructor(Type.EmptyTypes) != null;

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException exception)
        {
            return exception.Types.OfType<Type>();
        }
    }
}
