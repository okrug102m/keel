namespace Keel.Notifications.Models;

/// <summary>
/// Inline reply of a rich notification: a text field inside the shade, without opening the application.
/// </summary>
/// <remarks>
/// <see cref="Key"/> is the key of the <c>RemoteInput</c> result and must stay stable for the lifetime of a
/// notification, because the reply returns under that key. The reply occupies one of the
/// <see cref="RichNotificationLimits.Actions"/> places of the notification.
/// </remarks>
/// <param name="Key">Key the reply text comes back under; a stable constant of the application.</param>
/// <param name="Hint">Prompt of the input field, for example "Reply".</param>
public sealed record RichNotificationReply(string Key, string Hint);
