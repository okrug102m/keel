

namespace Keel.Abstractions.Services;

/// <summary>
/// Keeps the process alive while the application has work that must not be interrupted by the user leaving the
/// window: a call, a sync, the upload of a queued message.
/// </summary>
/// <remarks>
/// <para>
/// The contract is one sentence — "do not sleep while this work runs" — and says nothing about the work itself.
/// The application starts a session, runs what it needs and stops the session; the platform decides how it
/// keeps the process alive.
/// </para>
/// <para>
/// A platform without the notion reports <see cref="IsSupported"/> = <c>false</c>, and every call is a no-op
/// that returns a plain answer instead of throwing. The core, the desktop and the web register
/// <c>NoopBackgroundSession</c>; the Android package replaces it with a foreground service.
/// </para>
/// <para>
/// One session at a time is enough for every platform Keel supports: a phone has a single permanent
/// notification of a foreground service. A second <see cref="StartAsync"/> while the session is running
/// updates the request of the same session and reports success; <see cref="StopAsync"/> without a start does
/// nothing. The application-requested stop raises no <see cref="Stopped"/>: the caller already knows.
/// </para>
/// </remarks>
public interface IBackgroundSession
{
    /// <summary>
    /// Whether the platform can keep the process alive; <c>false</c> makes every method below a no-op that
    /// never throws.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Whether a session is running now. A session ended by the platform turns this back to <c>false</c>
    /// before <see cref="Stopped"/> is raised.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Asks the platform to keep the process alive for the work described by <paramref name="request"/>.
    /// </summary>
    /// <param name="request">What the work is for the application and what the user sees.</param>
    /// <param name="cancellationToken">Cancels the wait for the platform, not a session that has started.</param>
    /// <returns>
    /// <c>true</c> when the session is running; <c>false</c> when the platform has no such notion or refused.
    /// A refusal is a normal answer: the application finishes the work in the foreground or asks again later.
    /// </returns>
    Task<bool> StartAsync(BackgroundSessionRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// Ends the session; the platform may remove its notification only after this returns. A call without a
    /// running session does nothing.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait for the platform.</param>
    Task StopAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised when the platform ended a running session on its own, with the reason, on the UI thread: a report
    /// from another thread is marshalled through <see cref="Keel.Abstractions.Services.IUiDispatcher"/> unless
    /// <see cref="Keel.Runtime.KeelRuntime.RaisePortEventsOnUiThread"/> is <c>false</c>. Not raised for
    /// <see cref="StopAsync"/>: that stop is the caller's own.
    /// </summary>
    event EventHandler<BackgroundSessionStoppedEventArgs>? Stopped;
}
