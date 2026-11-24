namespace Keel.Notifications.Models;

/// <summary>
/// Button under a rich notification.
/// </summary>
/// <remarks>
/// A tap on a button brings the application back and reports <see cref="Id"/> and <see cref="Payload"/> through
/// <see cref="IRichNotificationService.ActionInvoked"/>, so the receiver of the event decides what the button
/// means. Android shows at most <see cref="RichNotificationLimits.Actions"/> buttons and the reply of
/// <see cref="RichNotification.ReplyAction"/> takes one of those places.
/// </remarks>
/// <param name="Id">Identifier of the action, reported when the user taps the button.</param>
/// <param name="Title">Text on the button.</param>
/// <param name="Icon">Encoded image of the button; <c>null</c> uses the icon of the application.</param>
/// <param name="Payload">Opaque data of the action, handed back unchanged with the tap.</param>
public sealed record RichNotificationAction(
  string Id,
  string Title,
  byte[]? Icon = null,
  string? Payload = null);
