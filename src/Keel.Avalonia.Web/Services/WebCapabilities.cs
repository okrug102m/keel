using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// What an Avalonia application in a browser can do: a link opens in a tab, the clipboard is the one of the
/// page, a file is picked through the file dialog of the browser, a notification comes from the page, and a
/// share or a photo exists exactly while the browser offers it.
/// </summary>
/// <remarks>
/// The set is <see cref="MobileCapabilities"/> bound to the ports of the web head: the notification flag follows
/// <see cref="INotificationService.IsSupported"/>, <see cref="IShareService.IsSupported"/> is a secure context
/// with <c>navigator.share</c>, and <see cref="IPhotoService.IsSupported"/> is a document with a file input. A
/// page served over HTTP therefore declares no share action, and a control with
/// <c>VisibleWhen.Capability="Share"</c> stays hidden.
/// </remarks>
public sealed class WebCapabilities : MobileCapabilities, IKeelDefault
{
    /// <summary>Creates the set over the ports of the page.</summary>
    /// <param name="notifications">Notification port registered by <c>AddKeelWeb</c>.</param>
    /// <param name="share">Share port registered by <c>AddKeelWeb</c>.</param>
    /// <param name="photo">Camera port registered by <c>AddKeelWeb</c>.</param>
    public WebCapabilities(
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
