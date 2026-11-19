using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="ICapabilityService"/> of the Android head: the phone opens links, uses the system clipboard and
/// picks files, and declares notifications exactly while the port of the head shows them.
/// </summary>
/// <remarks>
/// <para>
/// The set itself is <see cref="MobileCapabilities"/>: it lives in the Avalonia package and is compiled and
/// tested without the Android target. This type only binds the notification flag to
/// <see cref="INotificationService.IsSupported"/>, so the declaration and <c>AndroidNotificationService</c>
/// cannot disagree.
/// </para>
/// <para>
/// <see cref="Capability.Share"/> and <see cref="Capability.TakePhoto"/> stay out of the set: the framework has
/// no Android action behind them yet, and a view that asks for them keeps the button hidden instead of drawing
/// one that does nothing.
/// </para>
/// </remarks>
public sealed class AndroidCapabilities : MobileCapabilities
{
    /// <summary>Creates the set over the notification port of the head.</summary>
    /// <param name="notifications">Notification port registered by <c>AddKeelAndroid</c>.</param>
    public AndroidCapabilities(INotificationService notifications)
      : base(ShowsNotifications(notifications))
    {
    }

    private static bool ShowsNotifications(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        return notifications.IsSupported;
    }
}
