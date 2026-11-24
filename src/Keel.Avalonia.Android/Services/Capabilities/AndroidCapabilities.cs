using Keel.Abstractions.Services;


namespace Keel.Services.Capabilities;

/// <summary>
/// <see cref="ICapabilityService"/> of the Android head: the phone opens links, uses the system clipboard, picks
/// files, shares, takes photos and declares notifications exactly while the ports of the head do it.
/// </summary>
/// <remarks>
/// The set itself is <see cref="MobileCapabilities"/>: it lives in the Avalonia package and is compiled and
/// tested without the Android target. This type only binds every flag to the port registered by
/// <c>AddKeelAndroid</c> — <see cref="INotificationService.IsSupported"/>, <see cref="IShareService.IsSupported"/>
/// and <see cref="IPhotoService.IsSupported"/> — so the declaration and the implementations cannot disagree.
/// </remarks>
public sealed class AndroidCapabilities : MobileCapabilities, IKeelDefault
{
    /// <summary>Creates the set over the ports of the head.</summary>
    /// <param name="notifications">Notification port registered by <c>AddKeelAndroid</c>.</param>
    /// <param name="share">Share port registered by <c>AddKeelAndroid</c>.</param>
    /// <param name="photo">Camera port registered by <c>AddKeelAndroid</c>.</param>
    public AndroidCapabilities(
      INotificationService notifications,
      IShareService share,
      IPhotoService photo)
      : base(
          ShowsNotifications(notifications),
          ShowsShare(share),
          TakesPhotos(photo))
    {
    }

    private static bool ShowsNotifications(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        return notifications.IsSupported;
    }

    private static bool ShowsShare(IShareService share)
    {
        ArgumentNullException.ThrowIfNull(share);

        return share.IsSupported;
    }

    private static bool TakesPhotos(IPhotoService photo)
    {
        ArgumentNullException.ThrowIfNull(photo);

        return photo.IsSupported;
    }
}
