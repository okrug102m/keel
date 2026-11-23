using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Overlay screen: a full layer, a draggable corner window and the system picture-in-picture behind one
/// interface. The same view model serves all three.
/// </summary>
[View(typeof(OverlaysView))]
[Route("overlays")]
public partial class OverlaysViewModel : ViewModel
{
    private readonly IOverlayService _overlays;
    private readonly IPictureInPictureHost _pictureInPicture;

    /// <summary>Creates the screen over the overlay service and the picture-in-picture port.</summary>
    /// <param name="overlays">Service that draws the overlays over the root.</param>
    /// <param name="pictureInPicture">System picture-in-picture of the platform.</param>
    public OverlaysViewModel(IOverlayService overlays, IPictureInPictureHost pictureInPicture)
    {
        ArgumentNullException.ThrowIfNull(overlays);
        ArgumentNullException.ThrowIfNull(pictureInPicture);

        _overlays = overlays;
        _pictureInPicture = pictureInPicture;
        Status = pictureInPicture.IsSupported
          ? Strings.Get("L0233")
          : Strings.Get("L0231");
    }

    /// <summary>Line under the buttons.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Full-screen layer with a backdrop that dims the screen behind it.</summary>
    [Command]
    private async Task ShowLayerAsync(CancellationToken cancellationToken)
    {
        _ = await _overlays
          .ShowAsync<CallOverlayViewModel, object>(
            new OverlayOptions { Placement = OverlayPlacement.Center, Modal = true, CloseOnEscape = true },
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0201");
    }

    /// <summary>Corner window that can be dragged to any corner by a mouse or a finger.</summary>
    [Command]
    private async Task ShowCornerAsync(CancellationToken cancellationToken)
    {
        _ = await _overlays
          .ShowAsync<CallOverlayViewModel, object>(
            new OverlayOptions
            {
                Placement = OverlayPlacement.BottomRight,
                Width = 260,
                Height = 150,
                Draggable = true,
                TopMost = true,
            },
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0149");
    }

    /// <summary>Closes whatever is on top, which is what the system back gesture does.</summary>
    [Command]
    private void CloseTop() => _overlays.CloseTop();

    /// <summary>Opens the overlay without a single option: they come from <c>[Overlay]</c> on the model.</summary>
    [Command]
    private async Task ShowDeclaredAsync(CancellationToken cancellationToken)
    {
        _ = await _overlays.ShowAsync<CallOverlayViewModel, object>(cancellationToken: cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0150");
    }

    /// <summary>Asks the platform for the system mode; the stub of the desktop reports that it cannot.</summary>
    [Command]
    private void EnterPictureInPicture()
    {
        Status = _pictureInPicture.TryEnter(this)
          ? Strings.Get("L0230")
          : Strings.Get("L0229");
    }
}
