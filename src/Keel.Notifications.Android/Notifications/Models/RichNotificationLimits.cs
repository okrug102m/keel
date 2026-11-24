namespace Keel.Notifications.Models;

/// <summary>
/// Limits the platform puts on a rich notification, applied before anything reaches Android.
/// </summary>
public static class RichNotificationLimits
{
    /// <summary>
    /// Buttons Android shows before it collapses the rest into a menu: the format of a notification allows
    /// three, and the inline reply of <see cref="RichNotification.ReplyAction"/> takes one of them.
    /// </summary>
    public const int Actions = 3;

    /// <summary>
    /// Cuts <paramref name="actions"/> to what the platform shows.
    /// </summary>
    /// <param name="actions">Buttons of the notification; <c>null</c> gives an empty list.</param>
    /// <returns>The first <see cref="Actions"/> buttons in their original order.</returns>
    public static IReadOnlyList<RichNotificationAction> LimitActions(IEnumerable<RichNotificationAction>? actions)
      => Limit(actions, Actions);

    internal static IReadOnlyList<RichNotificationAction> Limit(
      IEnumerable<RichNotificationAction>? actions,
      int capacity)
    {
        if (actions is null || capacity <= 0)
        {
            return [];
        }

        var limited = new List<RichNotificationAction>(capacity);

        foreach (var action in actions)
        {
            if (action is null)
            {
                continue;
            }

            limited.Add(action);

            if (limited.Count == capacity)
            {
                break;
            }
        }

        return limited;
    }
}
