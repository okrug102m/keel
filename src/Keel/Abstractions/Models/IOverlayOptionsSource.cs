
namespace Keel.Abstractions.Models;

/// <summary>
/// View model that carries the options of its overlay, so a call site does not repeat them. The
/// <c>[Overlay]</c> attribute generates the implementation; <see cref="Keel.Abstractions.Services.IOverlayService"/> uses it when the
/// caller passes no <see cref="Keel.Models.Overlays.OverlayOptions"/> of its own.
/// </summary>
/// <example>
/// <code>
/// [Overlay(Placement = OverlayPlacement.BottomRight, Width = 220, Height = 140, Draggable = true)]
/// public sealed partial class CallViewModel : ViewModel;
///
/// // The attribute supplies placement, size and flags.
/// await overlays.ShowAsync&lt;CallViewModel, object&gt;();
/// </code>
/// </example>
public interface IOverlayOptionsSource
{
    /// <summary>
    /// Options the overlay opens with when the caller passes none.
    /// </summary>
    OverlayOptions Options { get; }
}
