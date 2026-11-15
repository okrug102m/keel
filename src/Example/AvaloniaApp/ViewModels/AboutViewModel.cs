using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Window model that names its own window: the application passes no title, and the framework asks the model
/// through <see cref="IWindowTitle"/>.
/// </summary>
[View(typeof(AboutView))]
[DesignData(nameof(CreateDesign))]
public sealed partial class AboutViewModel : ViewModel, IWindowTitle
{
    /// <summary>Line of the window.</summary>
    public string Text { get; init; } = "Это окно открыто через IWindowService в своём scope контейнера.";

    /// <summary>Title the window gets without a line of code at the call site.</summary>
    public string? Title => "О программе";

    /// <summary>Instance the designer shows.</summary>
    /// <returns>A window model with a sample line.</returns>
    public static AboutViewModel CreateDesign() => new() { Text = "Пример для дизайнера: AboutViewModel." };
}
