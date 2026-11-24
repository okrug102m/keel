namespace Keel.Notifications.Models;

/// <summary>
/// What the presenter receives: the model after validation, the platform limits and the reply reservation.
/// </summary>
/// <remarks>
/// Creating the plan is where the model is checked: an identifier, a title and a channel are required, a
/// progress bar has a positive maximum, action identifiers are unique and the buttons fit into
/// <see cref="RichNotificationLimits.Actions"/> together with the reply. Nothing below this line draws.
/// </remarks>
internal sealed record RichNotificationPlan(
  string Id,
  RichNotificationChannel Channel,
  string Title,
  string? Text,
  string? SubText,
  byte[]? Avatar,
  string? GroupKey,
  RichNotificationPerson? Person,
  IReadOnlyList<RichNotificationAction> Actions,
  RichNotificationReply? Reply,
  bool FullScreenIntent,
  RichNotificationProgress? Progress,
  bool OnlyAlertOnce,
  TimeSpan? TimeoutAfter,
  string? Payload)
{
    internal bool UsesMessagingStyle => Person is not null;

    internal static RichNotificationPlan Create(RichNotification notification)
    {
        ArgumentNullException.ThrowIfNull(notification);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Title);
        ArgumentNullException.ThrowIfNull(notification.Channel);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Channel.Id);
        ArgumentException.ThrowIfNullOrWhiteSpace(notification.Channel.Name);

        if (!Enum.IsDefined(notification.Channel.Importance))
        {
            throw new ArgumentOutOfRangeException(
              nameof(notification),
              notification.Channel.Importance,
              "The importance of a channel is not a value of RichNotificationImportance.");
        }

        var reply = ReplyOf(notification.ReplyAction);

        return new RichNotificationPlan(
          notification.Id,
          notification.Channel,
          notification.Title,
          notification.Text,
          notification.SubText,
          notification.Avatar,
          notification.GroupKey,
          notification.Person,
          ActionsOf(notification.Actions, reply is null ? RichNotificationLimits.Actions : RichNotificationLimits.Actions - 1),
          reply,
          notification.FullScreenIntent,
          ProgressOf(notification.Progress),
          notification.OnlyAlertOnce,
          TimeoutOf(notification.TimeoutAfter),
          notification.Payload);
    }

    private static List<RichNotificationAction> ActionsOf(
      IEnumerable<RichNotificationAction>? actions,
      int capacity)
    {
        if (actions is null || capacity <= 0)
        {
            return [];
        }

        // One identifier is one button: a second request code for the same action would only replace the
        // pending intent of the first. The duplicates are dropped before the cut, so a repeat does not eat a
        // place of a button that would have been shown.
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var unique = new List<RichNotificationAction>(capacity);

        foreach (var action in actions)
        {
            if (action is null)
            {
                continue;
            }

            ArgumentException.ThrowIfNullOrWhiteSpace(action.Id);
            ArgumentException.ThrowIfNullOrWhiteSpace(action.Title);

            if (!seen.Add(action.Id))
            {
                continue;
            }

            unique.Add(action);

            if (unique.Count == capacity)
            {
                break;
            }
        }

        return unique;
    }

    private static RichNotificationReply? ReplyOf(RichNotificationReply? reply)
    {
        if (reply is null)
        {
            return null;
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(reply.Key);
        ArgumentException.ThrowIfNullOrWhiteSpace(reply.Hint);

        return reply;
    }

    private static RichNotificationProgress? ProgressOf(RichNotificationProgress? progress)
    {
        if (progress is null)
        {
            return null;
        }

        if (progress.Max <= 0)
        {
            throw new ArgumentOutOfRangeException(
              nameof(progress),
              progress.Max,
              "The maximum of a progress bar has to be positive.");
        }

        return progress.Indeterminate
          ? progress with { Current = 0 }
          : progress with { Current = Math.Clamp(progress.Current, 0, progress.Max) };
    }

    private static TimeSpan? TimeoutOf(TimeSpan? timeout) =>
      timeout is { } value && value > TimeSpan.Zero ? value : null;
}
