
namespace Keel.Models.Notifications;

/// <summary>
/// A tap on a system notification, handed back to the application with the data it put into
/// <see cref="Keel.Models.Notifications.NotificationMessage.Payload"/>.
/// </summary>
/// <param name="Id">Identifier of the notification that was tapped.</param>
/// <param name="Payload">Opaque data of that notification; <c>null</c> when it carried none.</param>
public sealed record NotificationActivation(string Id, string? Payload = null);
