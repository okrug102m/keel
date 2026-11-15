using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>Overlay of the call: the same screen as a full layer and as a corner window.</summary>
[View(typeof(CallOverlayView))]
public partial class CallOverlayViewModel : ViewModel
{
    private readonly IOverlayService _overlays;

    /// <summary>Creates the overlay over the service that closes it.</summary>
    /// <param name="overlays">Service the overlay was opened with.</param>
    public CallOverlayViewModel(IOverlayService overlays)
    {
        ArgumentNullException.ThrowIfNull(overlays);

        _overlays = overlays;
        Caption = "Звонок идёт";
    }

    /// <summary>Line of the overlay.</summary>
    [Observable]
    public partial string? Caption { get; set; }

    [Command]
    private void HangUp() => _overlays.Close(this);
}
