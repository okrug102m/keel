namespace Keel.Notifications.Models;

/// <summary>
/// Decision about a channel of one notification: create it or leave the existing one alone, and the importance
/// it ends up with.
/// </summary>
/// <remarks>
/// Android allows an application to create a channel once and forbids lowering its importance afterwards;
/// a request with a lower or equal importance would be ignored, and repeating it only churns the settings of
/// the user. The plan therefore creates a channel that does not exist, asks again only to raise the importance,
/// and otherwise keeps what the system holds.
/// </remarks>
/// <param name="Create">True when the channel has to be created.</param>
/// <param name="Importance">Importance the channel has after the call: never lower than the existing one.</param>
internal readonly record struct NotificationChannelPlan(bool Create, RichNotificationImportance Importance)
{
    internal static NotificationChannelPlan Decide(
      RichNotificationImportance? existing,
      RichNotificationImportance requested)
    {
        if (existing is not { } current)
        {
            return new NotificationChannelPlan(true, requested);
        }

        return requested > current
          ? new NotificationChannelPlan(true, requested)
          : new NotificationChannelPlan(false, current);
    }
}
