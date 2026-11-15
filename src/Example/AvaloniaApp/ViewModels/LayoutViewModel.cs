using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Layout screen: one markup, three shapes. <c>ResponsiveContent</c> picks the body by width, and
/// <c>Adaptive</c> publishes the class and the orientation so a style or a behavior reads one value.
/// </summary>
[View(typeof(LayoutView))]
[Route("layout")]
public partial class LayoutViewModel : ViewModel
{
    /// <summary>Creates the screen with the hint about the width classes.</summary>
    public LayoutViewModel() =>
      Status = "Сузьте окно: ниже 600 — compact, до 1024 — normal, дальше — wide.";

    /// <summary>Line under the shapes: what the current width class means.</summary>
    [Observable]
    public partial string? Status { get; set; }
}
