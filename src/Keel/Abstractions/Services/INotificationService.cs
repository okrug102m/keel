
namespace Keel.Abstractions.Services;

/// <summary>
/// System notifications: the message the user sees while the application is in the background, and the tap
/// that brings them back.
/// </summary>
/// <remarks>
/// <para>
/// The core registers <c>NoopNotificationService</c>, whose <see cref="IsSupported"/> is <c>false</c>: an
/// application that references no platform package keeps working and can still raise the same calls. The
/// mobile packages replace it with the platform implementation.
/// </para>
/// <para>
/// <see cref="RequestPermissionAsync"/> is the shortcut of this port: one boolean about notifications only. It
/// stays for the screens that already call it, and it answers the same question as
/// <see cref="Keel.Abstractions.Services.IPermissionService.RequestAsync"/> with <see cref="Keel.Models.Platform.Capability.Notifications"/> — the difference is
/// that the permission service separates a refusal that can be retried from one the system remembers, and asks
/// for the microphone and the camera as well. A screen that wants the three states asks the permission service
/// instead; a notification refused through one is refused through the other, because both end in the same
/// setting of the system.
/// </para>
/// <para>
/// A tap has two paths, because the application may not be running when it happens. While it is alive the
/// activation arrives through <see cref="Activated"/>; a tap that started the application from scratch is
/// kept until somebody asks for it through <see cref="TakeActivation"/>. Both are raised on the UI thread.
/// </para>
/// </remarks>
public interface INotificationService
{
    /// <summary>
    /// True when the platform can show system notifications; false leaves every method below a no-op.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Asks the user for the permission the platform needs, once; a granted or not needed permission returns
    /// <c>true</c> without asking again, and a refusal is not an error.
    /// </summary>
    /// <returns><c>true</c> when notifications may be shown.</returns>
    Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows <paramref name="message"/>, replacing a notification with the same
    /// <see cref="Keel.Models.Notifications.NotificationMessage.Id"/> that is still on screen.
    /// </summary>
    Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the notification with the given identifier; an unknown one is ignored.
    /// </summary>
    Task CancelAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes every notification this application has shown.
    /// </summary>
    Task CancelAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the activation that arrived before anyone could listen — a tap that started the application —
    /// and forgets it, so the same tap is handled once.
    /// </summary>
    /// <returns>The pending activation, or <c>null</c> when there is none.</returns>
    NotificationActivation? TakeActivation();

    /// <summary>
    /// Raised when the user taps a notification while the application is running.
    /// </summary>
    event EventHandler<NotificationActivation>? Activated;
}
