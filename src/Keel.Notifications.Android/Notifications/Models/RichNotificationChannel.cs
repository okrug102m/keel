namespace Keel.Notifications.Models;

/// <summary>
/// Channel a rich notification belongs to: the Android setting the user sees in the system settings.
/// </summary>
/// <remarks>
/// The channel is created on the first notification that names it and never lowered afterwards. Android ties
/// sound, vibration and the heads-up banner to the channel rather than to the notification, so two
/// notifications of the same <see cref="Id"/> share one setting of the system.
/// </remarks>
/// <param name="Id">Stable identifier of the channel; changing it creates a second setting in the system.</param>
/// <param name="Name">Name the user reads in the notification settings.</param>
/// <param name="Description">Optional explanation shown under the name.</param>
/// <param name="Importance">How loudly the channel shows what arrives on it.</param>
public sealed record RichNotificationChannel(
  string Id,
  string Name,
  string? Description = null,
  RichNotificationImportance Importance = RichNotificationImportance.Default);
