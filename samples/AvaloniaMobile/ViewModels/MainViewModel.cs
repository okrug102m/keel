using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

using Keel.Models;

namespace AvaloniaMobile.ViewModels;

/// <summary>
/// The only screen of the head: it shows a dialog as an overlay, sends a notification and asks the system for
/// picture-in-picture — the three things a phone adds to the desktop.
/// </summary>
public partial class MainViewModel : ViewModel
{
    private readonly IOverlayService _overlays;
    private readonly INotificationService _notifications;
    private readonly IPictureInPictureHost _pictureInPicture;

    /// <summary>
    /// Creates the screen over the ports of the application.
    /// </summary>
    /// <param name="overlays">Draws dialogs over the root of the application.</param>
    /// <param name="notifications">System notifications of the platform.</param>
    /// <param name="pictureInPicture">System picture-in-picture of the platform.</param>
    public MainViewModel(
      IOverlayService overlays,
      INotificationService notifications,
      IPictureInPictureHost pictureInPicture)
    {
        ArgumentNullException.ThrowIfNull(overlays);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(pictureInPicture);

        _overlays = overlays;
        _notifications = notifications;
        _pictureInPicture = pictureInPicture;
        Status = "Dialogs are overlays here, and the system back button walks the same chain as on the desktop.";
    }

    /// <summary>
    /// Line under the title: the outcome of the last action.
    /// </summary>
    [Observable]
    public partial string? Status { get; set; }

    [Command]
    private async Task ShowDialogAsync(CancellationToken cancellationToken)
    {
        var result = await _overlays
          .ShowAsync<DialogViewModel, string>(new OverlayOptions { Modal = true }, cancellationToken)
          .ConfigureAwait(true);

        Status = result is null ? "The dialog was dismissed." : $"The dialog returned \"{result}\".";
    }

    [Command]
    private async Task NotifyAsync(CancellationToken cancellationToken)
    {
        if (!_notifications.IsSupported)
        {
            Status = "This build has no notification port.";
            return;
        }

        if (!await _notifications.RequestPermissionAsync(cancellationToken).ConfigureAwait(true))
        {
            Status = "The user did not allow notifications; nothing is shown.";
            return;
        }

        await _notifications
          .ShowAsync(
            new NotificationMessage("keel.demo", "Keel", "Tap to come back to the application.", Payload: "chat"),
            cancellationToken)
          .ConfigureAwait(true);

        Status = "The notification is sent; the tap comes back as an activation.";
    }

    [Command]
    private void EnterPictureInPicture()
    {
        Status = _pictureInPicture.TryEnter(this)
          ? "The system put the application into picture-in-picture."
          : "The system has no picture-in-picture for this screen.";
    }
}
