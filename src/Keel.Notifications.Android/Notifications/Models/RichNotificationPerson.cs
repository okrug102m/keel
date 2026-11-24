namespace Keel.Notifications.Models;

/// <summary>
/// Author of a message, for the conversation layout of a rich notification.
/// </summary>
/// <remarks>
/// A notification with a person is drawn as <c>MessagingStyle</c>: the name heads the message and the avatar
/// stands beside it. Without one the notification keeps the ordinary two-line layout of Android.
/// </remarks>
/// <param name="Name">Name shown as the author of the message.</param>
/// <param name="Avatar">Encoded image of the author; <c>null</c> leaves the system placeholder.</param>
public sealed record RichNotificationPerson(string Name, byte[]? Avatar = null);
