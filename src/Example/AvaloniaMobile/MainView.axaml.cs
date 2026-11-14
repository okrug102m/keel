using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvaloniaMobile;

/// <summary>
/// Single view of the application: the root every screen draws into on a phone.
/// </summary>
public partial class MainView : UserControl
{
    /// <summary>
    /// Creates the view from its XAML.
    /// </summary>
    public MainView() => AvaloniaXamlLoader.Load(this);
}
