namespace Keel;

/// <summary>
/// The values a registration applies to <see cref="KeelRuntime"/>: <c>AddKeel</c> and <c>AddKeelAvalonia</c>
/// accept a delegate that fills them, so the startup code names the settings once.
/// </summary>
public sealed class KeelOptions
{
    /// <inheritdoc cref="KeelRuntime.ErrorText" />
    public Func<Exception, string>? ErrorText { get; set; }

    /// <inheritdoc cref="KeelRuntime.UnhandledError" />
    public Action<Exception>? UnhandledError { get; set; }

    /// <inheritdoc cref="KeelRuntime.TimeProvider" />
    public TimeProvider? TimeProvider { get; set; }

    /// <summary>
    /// Whether the events of the ports run on the UI thread; <c>null</c> keeps
    /// <see cref="KeelRuntime.RaisePortEventsOnUiThread"/>, whose default is <c>true</c>. Set <c>false</c> for a
    /// head that has no UI in the process and needs the thread of the platform.
    /// </summary>
    public bool? RaisePortEventsOnUiThread { get; set; }

    /// <summary>
    /// Copies the values that were filled into <see cref="KeelRuntime"/>; a member left unset keeps what the
    /// application assigned directly.
    /// </summary>
    internal void Apply()
    {
        if (ErrorText is not null)
        {
            KeelRuntime.ErrorText = ErrorText;
        }

        if (UnhandledError is not null)
        {
            KeelRuntime.UnhandledError = UnhandledError;
        }

        if (TimeProvider is not null)
        {
            KeelRuntime.TimeProvider = TimeProvider;
        }

        if (RaisePortEventsOnUiThread is { } raiseOnUiThread)
        {
            KeelRuntime.RaisePortEventsOnUiThread = raiseOnUiThread;
        }
    }
}
