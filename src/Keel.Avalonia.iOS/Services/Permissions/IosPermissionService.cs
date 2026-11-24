using AVFoundation;
using Keel.Abstractions.Services;
using UserNotifications;

using Keel.Models.Permissions;
using Keel.Models.Platform;


namespace Keel.Services.Permissions;

/// <summary>
/// <see cref="IPermissionService"/> of the iOS head: the authorization of AVFoundation for the microphone and
/// the camera, and the notification center for notifications.
/// </summary>
/// <remarks>
/// <para>
/// iOS asks once. A refusal is never followed by a dialog the application could trigger, so it is reported as
/// <see cref="PermissionResult.PermanentlyDenied"/> and the screen has to send the user to the settings of the
/// application; <see cref="PermissionResult.Denied"/> does not occur on this head.
/// </para>
/// <para>
/// Notifications go through <see cref="INotificationService.RequestPermissionAsync"/>, the port the head already
/// registered: the two answers cannot disagree, and the restriction of iOS is the same for both.
/// </para>
/// <para>
/// A capability without a runtime authorization — a link, the clipboard, a picked file — is
/// <see cref="PermissionResult.Granted"/>, and the <c>Info.plist</c> still has to declare
/// <c>NSMicrophoneUsageDescription</c> and <c>NSCameraUsageDescription</c>: without the text the application
/// terminates at the first request.
/// </para>
/// </remarks>
public sealed class IosPermissionService : PermissionServiceBase, IKeelDefault
{
    private readonly INotificationService _notifications;

    /// <summary>
    /// Creates the service over the notification port of the head.
    /// </summary>
    /// <param name="notifications">Notification port registered by <c>AddKeelIos</c>.</param>
    public IosPermissionService(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        _notifications = notifications;
    }

    /// <inheritdoc />
    protected override async Task<PermissionResult> RequestOneAsync(
      Capability capability,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return capability switch
        {
            Capability.Microphone => await RequestMediaAsync(AVAuthorizationMediaType.Audio).ConfigureAwait(true),
            Capability.Camera => await RequestMediaAsync(AVAuthorizationMediaType.Video).ConfigureAwait(true),
            Capability.Notifications => await RequestNotificationsAsync().ConfigureAwait(true),
            _ => PermissionResult.Granted,
        };
    }

    private static async Task<PermissionResult> RequestMediaAsync(AVAuthorizationMediaType mediaType)
    {
        var status = AVCaptureDevice.GetAuthorizationStatus(mediaType);

        if (status == AVAuthorizationStatus.NotDetermined)
        {
            var granted = await AVCaptureDevice.RequestAccessForMediaTypeAsync(mediaType).ConfigureAwait(true);

            return PermissionResults.FromAnswer(granted, canAskAgain: false);
        }

        return PermissionResults.FromAnswer(status == AVAuthorizationStatus.Authorized, canAskAgain: false);
    }

    private async Task<PermissionResult> RequestNotificationsAsync()
    {
        var settings = await UNUserNotificationCenter.Current.GetNotificationSettingsAsync().ConfigureAwait(true);

        if (settings.AuthorizationStatus == UNAuthorizationStatus.NotDetermined)
        {
            var granted = await _notifications.RequestPermissionAsync().ConfigureAwait(true);

            return PermissionResults.FromAnswer(granted, canAskAgain: false);
        }

        var allowed = settings.AuthorizationStatus is UNAuthorizationStatus.Authorized
          or UNAuthorizationStatus.Provisional
          or UNAuthorizationStatus.Ephemeral;

        return PermissionResults.FromAnswer(allowed, canAskAgain: false);
    }
}
