using AvaloniaApp.Services;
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
      Status = Strings.Get("L0263");

    /// <summary>Line under the shapes: what the current width class means.</summary>
    [Observable]
    public partial string? Status { get; set; }
}
