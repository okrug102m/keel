namespace Keel;

/// <summary>
/// The values a registration applies to <see cref="KeelRuntime"/>: <c>AddKeel</c>, <c>AddKeelWpf</c> and
/// <c>AddKeelAvalonia</c> accept a delegate that fills them, so the startup code names the settings once.
/// </summary>
public sealed class KeelOptions
{
    /// <inheritdoc cref="KeelRuntime.ErrorText" />
    public Func<Exception, string>? ErrorText { get; set; }

    /// <inheritdoc cref="KeelRuntime.UnhandledError" />
    public Action<Exception>? UnhandledError { get; set; }

    /// <summary>
    /// Copies the values that were filled into <see cref="KeelRuntime"/>; a member left unset keeps what the
    /// application assigned directly.
    /// </summary>
    internal void Apply()
    {
        if (ErrorText != null)
        {
            KeelRuntime.ErrorText = ErrorText;
        }

        if (UnhandledError != null)
        {
            KeelRuntime.UnhandledError = UnhandledError;
        }
    }
}
