namespace Keel.Notifications.Models;

/// <summary>
/// Extras the package puts into the intent of a tap.
/// </summary>
/// <remarks>
/// <see cref="Id"/> and <see cref="Payload"/> are the two extras <c>AndroidNotificationService</c> of the core
/// reads, written with the same names on purpose: a tap on a rich notification goes through
/// <c>TakeActivation</c> and <c>Activated</c> of <see cref="Keel.Abstractions.Services.INotificationService"/>, so the
/// navigation of the application is written once for both ports. The remaining extras describe the button or
/// the reply and never reach the core.
/// </remarks>
internal static class NotificationRoute
{
    internal const string Id = "keel.notification.id";
    internal const string Payload = "keel.notification.payload";
    internal const string Notification = "keel.notifications.rich.id";
    internal const string Action = "keel.notifications.rich.action";
    internal const string ActionPayload = "keel.notifications.rich.action.payload";
    internal const string ReplyKey = "keel.notifications.rich.reply.key";
}
