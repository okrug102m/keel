namespace Keel.Notifications.Models;

/// <summary>
/// A tap on a button of a rich notification.
/// </summary>
/// <remarks>
/// Raised on the thread the platform delivers the tap on — the UI thread of Android — after the notification is
/// gone from the shade. A tap that started the application from scratch is kept by the core as an activation,
/// so the navigation of the application still runs once.
/// </remarks>
/// <param name="NotificationId">Identifier of the notification that carried the button.</param>
/// <param name="ActionId">Identifier of the button that was tapped.</param>
/// <param name="ActionPayload">Payload of that button; <c>null</c> when it carried none.</param>
/// <param name="Payload">Payload of the notification; <c>null</c> when it carried none.</param>
public sealed record RichNotificationActionEvent(
  string NotificationId,
  string ActionId,
  string? ActionPayload = null,
  string? Payload = null);
