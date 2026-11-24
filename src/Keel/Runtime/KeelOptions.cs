namespace Keel.Runtime;

/// <summary>
/// The values a registration applies to <see cref="Keel.Runtime.KeelRuntime"/>: <c>AddKeel</c> and <c>AddKeelAvalonia</c>
/// accept a delegate that fills them, so the startup code names the settings once.
/// </summary>
public sealed class KeelOptions
{
    private string? _applicationName;

    /// <summary>
    /// Name of the application, used as the folder Keel keeps its files in. When it is not set, the name of
    /// the entry assembly is used, and <c>"Keel"</c> when that is empty; the full rule is on
    /// <see cref="Keel.Runtime.KeelRuntime.ApplicationName"/>.
    /// </summary>
    /// <remarks>
    /// The name is a folder name, so it may not be empty, surrounded by whitespace, contain a path separator or
    /// a character a folder name cannot contain. Two applications on one machine get separate folders by naming
    /// different values here, for example <c>AddKeel(options =&gt; options.ApplicationName = "Knot")</c>.
    /// </remarks>
    /// <exception cref="ArgumentException">The value cannot be used as a folder name.</exception>
    public string? ApplicationName
    {
        get => _applicationName;
        set
        {
            ApplicationNameRules.Validate(value, nameof(ApplicationName));
            _applicationName = value;
        }
    }

    /// <inheritdoc cref="Keel.Runtime.KeelRuntime.ErrorText" />
    public Func<Exception, string>? ErrorText { get; set; }

    /// <inheritdoc cref="Keel.Runtime.KeelRuntime.UnhandledError" />
    public Action<Exception>? UnhandledError { get; set; }

    /// <inheritdoc cref="Keel.Runtime.KeelRuntime.TimeProvider" />
    public TimeProvider? TimeProvider { get; set; }

    /// <summary>
    /// Whether the events of the ports run on the UI thread; <c>null</c> keeps
    /// <see cref="Keel.Runtime.KeelRuntime.RaisePortEventsOnUiThread"/>, whose default is <c>true</c>. Set <c>false</c> for a
    /// head that has no UI in the process and needs the thread of the platform.
    /// </summary>
    public bool? RaisePortEventsOnUiThread { get; set; }

    /// <summary>
    /// Copies the values that were filled into <see cref="Keel.Runtime.KeelRuntime"/>; a member left unset keeps what the
    /// application assigned directly.
    /// </summary>
    internal void Apply()
    {
        if (ApplicationName is not null)
        {
            KeelRuntime.ApplicationName = ApplicationName;
        }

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
