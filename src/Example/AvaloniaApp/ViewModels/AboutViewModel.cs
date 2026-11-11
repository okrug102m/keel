using AvaloniaApp.Views;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Minimal window view model shown through <c>IWindowService</c>.
/// </summary>
[View(typeof(AboutView))]
public sealed class AboutViewModel : ViewModel
{
    public string Text { get; } = "This window was opened through IWindowService in its own DI scope.";
}
