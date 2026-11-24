

namespace Keel.Models.Sessions;

/// <summary>
/// The state a platform reported through <see cref="Keel.Abstractions.Services.IBackgroundSession.Stopped"/> when it ended a session the
/// application did not stop itself.
/// </summary>
public sealed class BackgroundSessionStoppedEventArgs : EventArgs
{
    /// <summary>Creates the arguments of a stop.</summary>
    /// <param name="reason">Why the platform ended the session.</param>
    /// <param name="message">Text of the platform, when it has one; <c>null</c> otherwise.</param>
    public BackgroundSessionStoppedEventArgs(BackgroundSessionStopReason reason, string? message = null)
    {
        Reason = reason;
        Message = message;
    }

    /// <summary>Why the platform ended the session.</summary>
    public BackgroundSessionStopReason Reason { get; }

    /// <summary>
    /// Text of the platform for the application log, when the platform supplied one. It is not meant for the
    /// user: a screen shows a message of its own, chosen by <see cref="Reason"/>.
    /// </summary>
    public string? Message { get; }
}
