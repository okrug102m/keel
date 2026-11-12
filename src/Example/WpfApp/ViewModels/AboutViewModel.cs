using Keel.Attributes;
using Keel.ViewModels;
using WpfApp.Views;

namespace WpfApp.ViewModels;

/// <summary>
/// Minimal window view model shown through <c>IWindowService</c>.
/// </summary>
[View(typeof(AboutView))]
[DesignData(nameof(CreateDesign))]
public sealed partial class AboutViewModel : ViewModel
{
    public string Text { get; init; } = "This window was opened through IWindowService in its own DI scope.";

    /// <summary>
    /// Sample for the XAML designer: no services, no network, created once.
    /// </summary>
    public static AboutViewModel CreateDesign() => new() { Text = "Design-time sample of AboutViewModel." };
}
