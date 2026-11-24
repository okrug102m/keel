

namespace Keel.Attributes;

/// <summary>
/// Declares the options of an overlay once, on its view model: the generator adds an
/// <see cref="Keel.Abstractions.Models"/> implementation, and an overlay opened without explicit options uses
/// these defaults.
/// </summary>
/// <remarks>
/// Only the members that are written are generated; everything else keeps the default of
/// <see cref="Keel.Models.Overlays"/>. The containing type must be <c>partial</c>. An explicit
/// <see cref="Keel.Models.Overlays"/> passed to the service still wins, so one view model can be opened as a
/// full-screen layer in one place and as a corner window in another.
/// </remarks>
/// <example>
/// <code>
/// [Overlay(Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140, Draggable = true, Modal = false)]
/// public sealed partial class CallViewModel : ViewModel;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class OverlayAttribute : Attribute
{
    /// <summary>Edge or corner the overlay is anchored to; <see cref="Keel.Models.Overlays.OverlayPlacement.Center"/> by default.</summary>
    public OverlayPlacement Placement { get; set; } = OverlayPlacement.Center;

    /// <summary>Whether the overlay blocks the content under it; <c>true</c> by default.</summary>
    public bool Modal { get; set; } = true;

    /// <summary>Whether Escape closes the overlay; <c>true</c> by default.</summary>
    public bool CloseOnEscape { get; set; } = true;

    /// <summary>Whether a press outside the overlay closes it; <c>false</c> by default.</summary>
    public bool CloseOnClickOutside { get; set; }

    /// <summary>Width of the overlay; <see cref="double.NaN"/> keeps the size its template asks for.</summary>
    public double Width { get; set; } = double.NaN;

    /// <summary>Height of the overlay; <see cref="double.NaN"/> keeps the size its template asks for.</summary>
    public double Height { get; set; } = double.NaN;

    /// <summary>Distance from the edge for the corner placements; <see cref="Keel.Models.Overlays.OverlayOptions.DefaultInset"/> by default.</summary>
    public double Inset { get; set; } = OverlayOptions.DefaultInset;

    /// <summary>Whether the overlay can be dragged with a mouse or a finger.</summary>
    public bool Draggable { get; set; }

    /// <summary>Whether the overlay stays above the ones opened later.</summary>
    public bool TopMost { get; set; }

    /// <summary>Whether the safe area of the screen is ignored.</summary>
    public bool IgnoreSafeArea { get; set; }
}
