

namespace Keel.Models.Sessions;

/// <summary>
/// What the application asks the platform to keep alive: a reason of its own and the words the user sees in
/// the permanent notification of the system.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Reason"/> is an identifier the application chooses — <c>"call"</c>, <c>"sync"</c>, the name of a
/// queue — and the framework never parses it. <see cref="Title"/> and <see cref="Body"/> are shown by the
/// platform that needs a visible notification for the session, so they are the only part a user reads.
/// </para>
/// <para>
/// The request carries no work: the application starts the session, runs what it needs and stops the session.
/// The platform is told only that something is running while the process must not be slept.
/// </para>
/// </remarks>
public sealed record BackgroundSessionRequest
{
    /// <summary>Creates the request the application hands to <see cref="Keel.Abstractions.Services.IBackgroundSession.StartAsync"/>.</summary>
    /// <param name="reason">Stable identifier of the work; not shown to the user.</param>
    /// <param name="title">First line of the permanent notification.</param>
    /// <param name="body">Second line; <c>null</c> leaves the notification with the title only.</param>
    public BackgroundSessionRequest(string reason, string title, string? body = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        Reason = reason;
        Title = title;
        Body = body;
    }

    /// <summary>Stable identifier of the work; the framework never parses it.</summary>
    public string Reason { get; }

    /// <summary>First line of the permanent notification.</summary>
    public string Title { get; }

    /// <summary>Second line of the permanent notification, or <c>null</c> for the title only.</summary>
    public string? Body { get; }
}
