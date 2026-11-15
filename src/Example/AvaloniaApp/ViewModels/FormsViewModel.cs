using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Form screen: the screen itself is a plain screen, and the form it shows is the model that carries the rules
/// and the messages.
/// </summary>
[View(typeof(FormsView))]
[Route("forms")]
public partial class FormsViewModel : ViewModel
{
    /// <summary>The form the screen shows; it owns the rules, the messages and the submit command.</summary>
    public BookingForm Form { get; } = new();
}
