using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// What a head that offers more than a desktop can do: a link, the clipboard and a picked file, plus the
/// notifications, the share action and the camera the head really has.
/// </summary>
/// <remarks>
/// <para>
/// The set is a property of the head, not of the view. A head derives from this type and takes every flag from
/// the port it registered — <see cref="INotificationService.IsSupported"/>,
/// <see cref="IShareService.IsSupported"/> and <see cref="IPhotoService.IsSupported"/> — so the declaration
/// cannot promise what the platform does not do.
/// </para>
/// <para>
/// The type is here, in the shared Avalonia package, and not in a platform package, because the set is data: the
/// Android and web packages only bind it to their ports.
/// </para>
/// </remarks>
public class MobileCapabilities : ICapabilityService
{
    /// <summary>Creates the set of a head.</summary>
    /// <param name="notifications">Whether the head posts notifications the system shows outside the application.</param>
    /// <param name="share">Whether the head has a share action behind <see cref="IShareService"/>.</param>
    /// <param name="takePhoto">Whether the head has a camera behind <see cref="IPhotoService"/>.</param>
    public MobileCapabilities(bool notifications, bool share = false, bool takePhoto = false)
    {
        Supported = Capability.OpenLink | Capability.Clipboard | Capability.PickFiles
          | (notifications ? Capability.Notifications : Capability.None)
          | (share ? Capability.Share : Capability.None)
          | (takePhoto ? Capability.TakePhoto : Capability.None);
    }

    /// <inheritdoc />
    public Capability Supported { get; }
}
