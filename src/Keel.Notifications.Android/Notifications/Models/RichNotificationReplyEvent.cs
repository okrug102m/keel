namespace Keel.Notifications.Models;

/// <summary>
/// Text the user typed into the inline reply of a rich notification.
/// </summary>
/// <remarks>
/// Raised on the UI thread of Android. The reply is delivered while the process of the application is alive:
/// the broadcast receiver of the package is registered at run time, so a notification that outlives the process
/// should offer an action with a payload instead of a reply.
/// </remarks>
/// <param name="NotificationId">Identifier of the notification the text was typed into.</param>
/// <param name="ReplyKey">Key of the <see cref="RichNotificationReply"/> the text belongs to.</param>
/// <param name="Text">What the user typed; never blank.</param>
/// <param name="Payload">Payload of the notification; <c>null</c> when it carried none.</param>
public sealed record RichNotificationReplyEvent(
  string NotificationId,
  string ReplyKey,
  string Text,
  string? Payload = null);
