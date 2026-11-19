namespace Keel.Tests;

/// <summary>
/// Saves the <see cref="KeelRuntime"/> values and restores them on dispose: the settings are static, and the
/// tests of a collection share them.
/// </summary>
internal sealed class RuntimeScope : IDisposable
{
    private readonly Func<Exception, string>? _errorText;
    private readonly Action<Exception>? _unhandledError;
    private readonly TimeProvider _timeProvider;
    private readonly bool _raisePortEventsOnUiThread;
    private readonly string _applicationName;

    private RuntimeScope()
    {
        _errorText = KeelRuntime.ErrorText;
        _unhandledError = KeelRuntime.UnhandledError;
        _timeProvider = KeelRuntime.TimeProvider;
        _raisePortEventsOnUiThread = KeelRuntime.RaisePortEventsOnUiThread;
        _applicationName = KeelRuntime.ApplicationName;
    }

    public static RuntimeScope With(
      Func<Exception, string>? errorText = null,
      Action<Exception>? unhandledError = null,
      TimeProvider? timeProvider = null,
      bool raisePortEventsOnUiThread = true)
    {
        var scope = new RuntimeScope();

        KeelRuntime.ErrorText = errorText;
        KeelRuntime.UnhandledError = unhandledError;
        KeelRuntime.TimeProvider = timeProvider ?? TimeProvider.System;
        KeelRuntime.RaisePortEventsOnUiThread = raisePortEventsOnUiThread;

        return scope;
    }

    public void Dispose()
    {
        KeelRuntime.ErrorText = _errorText;
        KeelRuntime.UnhandledError = _unhandledError;
        KeelRuntime.TimeProvider = _timeProvider;
        KeelRuntime.RaisePortEventsOnUiThread = _raisePortEventsOnUiThread;
        KeelRuntime.ApplicationName = _applicationName;
    }
}
