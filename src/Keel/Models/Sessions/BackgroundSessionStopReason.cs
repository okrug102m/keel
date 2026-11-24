
namespace Keel.Models.Sessions;

/// <summary>
/// Why a background session that was running is no longer running. The reason comes from the platform and is
/// meant to change what the application does next, not only to be logged.
/// </summary>
public enum BackgroundSessionStopReason
{
    /// <summary>
    /// The platform did not name a reason; <see cref="Keel.Models.Sessions.BackgroundSessionStoppedEventArgs.Message"/> may carry its
    /// own text. Treat it as an interruption: the work has to be finished in the foreground.
    /// </summary>
    Unknown = 0,

    /// <summary>
    /// The user or the system refused a permission the session needs — usually notifications, without which the
    /// permanent notification cannot be shown, or the foreground service permission itself.
    /// </summary>
    PermissionDenied = 1,

    /// <summary>
    /// The system does not allow a background session now: starting one from the background is restricted,
    /// battery saving forbids it, or the manifest does not declare the service. Nothing is wrong with the work
    /// itself; the application can ask again when it becomes visible.
    /// </summary>
    SystemRestricted = 2,

    /// <summary>
    /// The system ended the session after the time limit of its type — six hours for a data sync on Android 15,
    /// for one. The work has to be continued in a new session or finished in the foreground.
    /// </summary>
    ServiceLimit = 3,

    /// <summary>
    /// The session was destroyed for another reason: the task was removed, the application was updated, or the
    /// system reclaimed the process after reporting it. The work has to be resumed when the application starts.
    /// </summary>
    Interrupted = 4,
}
