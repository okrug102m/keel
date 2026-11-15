namespace Keel;

/// <summary>
/// Settings the application assigns once at startup: how an exception becomes the text the user sees and
/// where an error of a background operation goes.
/// </summary>
/// <remarks>
/// Assign the members from the startup path, for example in <c>AddKeel(options =&gt; ...)</c>, before the
/// first window is shown; reading them is lock-free, so a later write races with the readers.
/// </remarks>
public static class KeelRuntime
{
    /// <summary>
    /// Turns an exception into the text shown to the user, usually a localized sentence instead of the
    /// technical message; <c>null</c> keeps <see cref="Exception.Message"/>.
    /// </summary>
    public static Func<Exception, string>? ErrorText { get; set; }

    /// <summary>
    /// Single receiver for the errors of background operations nobody awaits, which is where logging
    /// belongs; <c>null</c> means the error is observed and dropped.
    /// </summary>
    public static Action<Exception>? UnhandledError { get; set; }

    /// <summary>
    /// Clock of every wait and timestamp the framework takes, so a test drives them instead of sleeping; the
    /// system clock unless the application assigns another one, usually a manual one in a test.
    /// </summary>
    /// <remarks>
    /// A control timer is not part of this: <c>DispatcherTimer</c> stays, because it is the only way to touch
    /// the visual tree from a tick without a hop to another thread.
    /// </remarks>
    public static TimeProvider TimeProvider
    {
        get => _timeProvider;
        set => _timeProvider = value ?? throw new ArgumentNullException(nameof(value));
    }

    private static TimeProvider _timeProvider = TimeProvider.System;
}
