namespace Keel.Notifications.Services;

/// <summary>
/// Rich notifications of Android: a channel, actions, an inline reply, an avatar, grouping, a progress bar and
/// a full-screen intent.
/// </summary>
/// <remarks>
/// <para>
/// The port is deliberately separate from <see cref="Keel.Abstractions.Services.INotificationService"/>: the core keeps
/// the plain "show this" that every platform understands, and this package carries the model of one of them.
/// An application that references the package registers it with <c>AddKeelRichNotifications</c>; an
/// application that only needs a title and a body keeps using the core port.
/// </para>
/// <para>
/// The tap on a notification is not an event of this port: the payload travels the same route as the one of
/// <see cref="Keel.Abstractions.Services.INotificationService"/>, so the application has one navigation for both ports.
/// This port adds what only Android has — <see cref="ActionInvoked"/> for the buttons and
/// <see cref="ReplyReceived"/> for the text typed into the shade.
/// </para>
/// </remarks>
public interface IRichNotificationService
{
    /// <summary>
    /// Shows <paramref name="notification"/>, replacing the one with the same
    /// <see cref="RichNotification.Id"/> that is still on screen, and creates its channel if this is the first
    /// notification of that channel.
    /// </summary>
    /// <param name="notification">What to show.</param>
    /// <param name="cancellationToken">Abandons the call before it reaches the system.</param>
    /// <returns>A task that completes when the system took the notification.</returns>
    Task ShowAsync(RichNotification notification, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the notification with the given identifier; an unknown one is ignored.
    /// </summary>
    /// <param name="id">Identifier of the notification.</param>
    /// <param name="cancellationToken">Abandons the call before it reaches the system.</param>
    /// <returns>A task that completes when the system took the call.</returns>
    Task CancelAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every notification this application has shown.
    /// </summary>
    /// <param name="cancellationToken">Abandons the call before it reaches the system.</param>
    /// <returns>A task that completes when the system took the call.</returns>
    Task CancelAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Raised when the user taps a button of a rich notification.
    /// </summary>
    /// <remarks>
    /// A tap that started the application from scratch arrives before a screen has subscribed: it is kept and
    /// handed to the first subscriber once. The core keeps the same tap as an activation, so the navigation of
    /// the application runs in either case.
    /// </remarks>
    event EventHandler<RichNotificationActionEvent>? ActionInvoked;

    /// <summary>
    /// Raised when the user sends a text from the inline reply of a rich notification.
    /// </summary>
    event EventHandler<RichNotificationReplyEvent>? ReplyReceived;
}
