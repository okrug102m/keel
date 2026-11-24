
namespace Keel.Models.Notifications;

/// <summary>
/// One system notification: what the user sees outside the application and what comes back when they tap it.
/// </summary>
/// <remarks>
/// The message carries no platform types, so a screen can raise it without knowing whether the platform has
/// notifications at all. <see cref="Id"/> identifies the notification, which is how it is replaced or cancelled
/// later. <see cref="Payload"/> is the application's own string — usually a route or a key — and it is handed
/// back unchanged through <see cref="Keel.Models.Notifications.NotificationActivation"/>.
/// </remarks>
/// <param name="Id">Stable identifier of the notification; a repeat with the same id replaces the old one.</param>
/// <param name="Title">First line shown by the system.</param>
/// <param name="Body">Second line; <c>null</c> leaves the notification with the title only.</param>
/// <param name="Payload">Opaque data returned on activation; <c>null</c> when the tap opens nothing in particular.</param>
/// <param name="Silent">True to show it without sound or vibration.</param>
public sealed record NotificationMessage(
  string Id,
  string Title,
  string? Body = null,
  string? Payload = null,
  bool Silent = false);
