using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// What a phone head of Keel can do: a link, the clipboard and a picked file, as on the desktop, plus the
/// notifications the head really shows.
/// </summary>
/// <remarks>
/// <para>
/// The set is a property of the head, not of the view. A head derives from this type and takes the notification
/// flag from the port it registered — <see cref="INotificationService.IsSupported"/> — so the declaration cannot
/// promise what the platform does not do. Sharing and the camera are not part of the set: neither has an action
/// behind it yet, and a flag without an action would show a button that does nothing.
/// </para>
/// <para>
/// The type is here, in the shared Avalonia package, and not in a platform package, because the set is data: the
/// Android package only binds it to its activity.
/// </para>
/// </remarks>
public class MobileCapabilities : ICapabilityService
{
    /// <summary>Creates the set of a phone head.</summary>
    /// <param name="notifications">Whether the head posts notifications the system shows outside the application.</param>
    public MobileCapabilities(bool notifications)
    {
        Supported = Capability.OpenLink | Capability.Clipboard | Capability.PickFiles
          | (notifications ? Capability.Notifications : Capability.None);
    }

    /// <inheritdoc />
    public Capability Supported { get; }
}
