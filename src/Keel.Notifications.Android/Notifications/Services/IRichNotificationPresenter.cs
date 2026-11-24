namespace Keel.Notifications.Services;

/// <summary>
/// Boundary between the logic of the package and the drawing of Android.
/// </summary>
/// <remarks>
/// The interface has no Android type in it, so <see cref="RichNotificationService"/> — validation, channel
/// policy, identifiers and cancellation — is the same code on a plain .NET host, where the tests drive it
/// through a recording presenter instead of a system notification shade.
/// </remarks>
internal interface IRichNotificationPresenter
{
    /// <summary>
    /// Importance of an existing channel, or <c>null</c> when the system does not have it.
    /// </summary>
    /// <param name="channelId">Identifier of the channel.</param>
    RichNotificationImportance? ImportanceOf(string channelId);

    /// <summary>
    /// Creates a channel with the given importance.
    /// </summary>
    /// <param name="channel">Channel to create.</param>
    /// <param name="importance">Importance decided by the policy.</param>
    void CreateChannel(RichNotificationChannel channel, RichNotificationImportance importance);

    /// <summary>
    /// Shows a plan under the numeric identifier of the system.
    /// </summary>
    /// <param name="id">Identifier computed by <see cref="NotificationIds.Stable"/>.</param>
    /// <param name="plan">What to draw.</param>
    void Show(int id, RichNotificationPlan plan);

    /// <summary>
    /// Removes one notification of the system.
    /// </summary>
    /// <param name="id">Identifier computed by <see cref="NotificationIds.Stable"/>.</param>
    void Cancel(int id);

    /// <summary>
    /// Removes every notification of the application.
    /// </summary>
    void CancelAll();
}
