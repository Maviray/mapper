using System.Reflection;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Every reflection call the engine makes into the user's code: constructors, property getters and setters, and
/// collection methods. Each passes <see cref="BindingFlags.DoNotWrapExceptions"/>, so an exception that code throws
/// reaches the caller as it was thrown, with its own stack trace, instead of wrapped in a
/// <see cref="TargetInvocationException"/> (FU-02).
/// </summary>
internal static class UnwrappedReflection
{
    private const BindingFlags CreateInstanceFlags =
        BindingFlags.Public | BindingFlags.Instance | BindingFlags.CreateInstance | BindingFlags.DoNotWrapExceptions;

    public static object? GetValue(PropertyInfo property, object? target)
        => property.GetValue(target, BindingFlags.DoNotWrapExceptions, binder: null, index: null, culture: null);

    public static void SetValue(PropertyInfo property, object? target, object? value)
        => property.SetValue(target, value, BindingFlags.DoNotWrapExceptions, binder: null, index: null, culture: null);

    public static object? Invoke(MethodInfo method, object target, params object?[] arguments)
        => method.Invoke(target, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

    public static object Construct(ConstructorInfo constructor, object?[] arguments)
        => constructor.Invoke(BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

    /// <summary>Calls the public parameterless constructor of <paramref name="type"/>, or makes a struct's default.</summary>
    public static object? CreateInstance(Type type)
        => Activator.CreateInstance(type, CreateInstanceFlags, binder: null, args: null, culture: null);
}
