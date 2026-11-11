namespace Keel;

/// <summary>
/// Argument checks. Modern frameworks get the built-in throw helpers, .NET Framework the equivalent
/// hand-written throw, so call sites stay free of conditional compilation.
/// </summary>
internal static class Guards
{
    public static void NotNull(object? argument, string paramName)
    {
#if NET6_0_OR_GREATER
        ArgumentNullException.ThrowIfNull(argument, paramName);
#else
        if (argument is null)
        {
            throw new ArgumentNullException(paramName);
        }
#endif
    }

    public static void ThrowIfDisposed(bool disposed, object instance)
    {
#if NET7_0_OR_GREATER
        ObjectDisposedException.ThrowIf(disposed, instance);
#else
        if (disposed)
        {
            throw new ObjectDisposedException(instance.GetType().FullName);
        }
#endif
    }
}
