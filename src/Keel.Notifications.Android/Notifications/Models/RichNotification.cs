

namespace Keel.Notifications.Models;

/// <summary>
/// One rich notification of Android: the model the platform package understands and the core deliberately does
/// not carry.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="Keel.Models.Notifications.NotificationMessage"/> stays the transport of the core — an identifier, a title,
/// a body, an opaque payload and a silence flag — because that port exists on every platform. Channels,
/// actions, an inline reply, an avatar, grouping and a full-screen intent are the model of Android, so they
/// live here and cost nothing to an application that never asks for them.
/// </para>
/// <para>
/// <see cref="Payload"/> follows the same route as the payload of the core: a tap on the notification brings
/// the application back and comes out of
/// <see cref="Keel.Abstractions.Services.INotificationService.TakeActivation"/> or
/// <see cref="Keel.Abstractions.Services.INotificationService.Activated"/>. Navigation is therefore written once for
/// both ports.
/// </para>
/// </remarks>
/// <param name="Id">Stable identifier; a repeat with the same id replaces the notification on screen.</param>
/// <param name="Channel">Channel the notification belongs to.</param>
/// <param name="Title">First line of the notification; also the title of a conversation.</param>
/// <param name="Text">Body of the message; <c>null</c> leaves the title only.</param>
/// <param name="SubText">Third line of the collapsed notification; Android shows it in small type.</param>
/// <param name="Avatar">Encoded image shown as the large icon of the notification.</param>
/// <param name="GroupKey">Group the notification is drawn in; notifications of one key stay together.</param>
/// <param name="Person">Author of the message; a value turns on the conversation layout.</param>
/// <param name="Actions">Buttons under the notification, cut to the limit of the platform.</param>
/// <param name="ReplyAction">Inline reply of the shade; occupies one button of the limit.</param>
/// <param name="FullScreenIntent">True to open the application over the lock screen, like a call.</param>
/// <param name="Progress">Progress bar, for work the user waits on.</param>
/// <param name="OnlyAlertOnce">True to update the notification without a second sound or vibration.</param>
/// <param name="TimeoutAfter">How long the notification stays; <c>null</c> or zero means until cancelled.</param>
/// <param name="Payload">Opaque data handed back when the user taps the notification.</param>
public sealed record RichNotification(
  string Id,
  RichNotificationChannel Channel,
  string Title,
  string? Text = null,
  string? SubText = null,
  byte[]? Avatar = null,
  string? GroupKey = null,
  RichNotificationPerson? Person = null,
  IReadOnlyList<RichNotificationAction>? Actions = null,
  RichNotificationReply? ReplyAction = null,
  bool FullScreenIntent = false,
  RichNotificationProgress? Progress = null,
  bool OnlyAlertOnce = false,
  TimeSpan? TimeoutAfter = null,
  string? Payload = null);
