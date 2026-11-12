namespace Keel.Tests;

/// <summary>
/// Saves the <see cref="KeelRuntime"/> values and restores them on dispose: the settings are static, and the
/// tests of a collection share them.
/// </summary>
internal sealed class RuntimeScope : IDisposable
{
    private readonly Func<Exception, string>? _errorText;
    private readonly Action<Exception>? _unhandledError;

    private RuntimeScope()
    {
        _errorText = KeelRuntime.ErrorText;
        _unhandledError = KeelRuntime.UnhandledError;
    }

    public static RuntimeScope With(
      Func<Exception, string>? errorText = null,
      Action<Exception>? unhandledError = null)
    {
        var scope = new RuntimeScope();

        KeelRuntime.ErrorText = errorText;
        KeelRuntime.UnhandledError = unhandledError;

        return scope;
    }

    public void Dispose()
    {
        KeelRuntime.ErrorText = _errorText;
        KeelRuntime.UnhandledError = _unhandledError;
    }
}
