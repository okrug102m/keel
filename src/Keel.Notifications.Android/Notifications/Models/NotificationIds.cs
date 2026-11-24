namespace Keel.Notifications.Models;

/// <summary>
/// Identifier of a notification in the system.
/// </summary>
/// <remarks>
/// The hash is the FNV-1a of the core's <c>AndroidNotificationService</c>: the string hash of .NET is randomised
/// per process, so a stable function is what makes <see cref="IRichNotificationService.CancelAsync"/> find a
/// notification shown by the previous run — and what lets either port cancel a notification shown by the other.
/// </remarks>
internal static class NotificationIds
{
    internal static int Stable(string id)
    {
        var hash = 2166136261u;

        foreach (var symbol in id)
        {
            hash = (hash ^ symbol) * 16777619u;
        }

        return (int)(hash & 0x7FFFFFFF);
    }
}
