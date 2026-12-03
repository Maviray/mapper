using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Maviray.Mapper.Internal;

/// <summary>
/// Every reflection call the engine makes into the user's code: constructors, property getters and setters, and
/// collection methods. An exception that code throws reaches the caller as it was thrown, with its own stack trace,
/// instead of wrapped in a <see cref="TargetInvocationException"/> (FU-02).
/// </summary>
internal static class UnwrappedReflection
{
    public static object? GetValue(PropertyInfo property, object? target)
        => property.GetValue(target, BindingFlags.DoNotWrapExceptions, binder: null, index: null, culture: null);

    public static void SetValue(PropertyInfo property, object? target, object? value)
        => property.SetValue(target, value, BindingFlags.DoNotWrapExceptions, binder: null, index: null, culture: null);

    public static object? Invoke(MethodInfo method, object target, params object?[] arguments)
        => method.Invoke(target, BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

    public static object Construct(ConstructorInfo constructor, object?[] arguments)
        => constructor.Invoke(BindingFlags.DoNotWrapExceptions, binder: null, arguments, culture: null);

    /// <summary>Calls the public parameterless constructor of <paramref name="type"/>, or makes a struct's default.</summary>
    /// <remarks>
    /// The overload of <see cref="Activator.CreateInstance(Type)"/> that takes <see cref="BindingFlags"/> would avoid
    /// the wrapping, but it binds the constructor again on every call. This one uses the runtime's cached activator,
    /// and removes the one level of wrapping the runtime adds, keeping the original exception and its stack trace.
    /// </remarks>
    public static object? CreateInstance(Type type)
    {
        try
        {
            return Activator.CreateInstance(type);
        }
        catch (TargetInvocationException exception) when (exception.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(exception.InnerException).Throw();
            throw;
        }
    }
}
