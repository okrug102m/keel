using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Overlay of the call: the same screen as a full layer and as a corner window. Its options are declared once
/// on the model, so a call without arguments opens it where <c>[Overlay]</c> says.
/// </summary>
[View(typeof(CallOverlayView))]
[Overlay(
  Placement = OverlayPlacement.BottomRight,
  Width = 260,
  Height = 150,
  Draggable = true,
  TopMost = true,
  Modal = false,
  CloseOnEscape = true)]
public partial class CallOverlayViewModel : ViewModel
{
    private readonly IOverlayService _overlays;

    /// <summary>Creates the overlay over the service that closes it.</summary>
    /// <param name="overlays">Service the overlay was opened with.</param>
    public CallOverlayViewModel(IOverlayService overlays)
    {
        ArgumentNullException.ThrowIfNull(overlays);

        _overlays = overlays;
        Caption = Strings.Get("L0087");
    }

    /// <summary>Line of the overlay.</summary>
    [Observable]
    public partial string? Caption { get; set; }

    [Command]
    private void HangUp() => _overlays.Close(this);
}
