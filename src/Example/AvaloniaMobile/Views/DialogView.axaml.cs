using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvaloniaMobile.Views;

/// <summary>
/// View of the dialog of the head.
/// </summary>
public partial class DialogView : UserControl
{
    /// <summary>
    /// Creates the view from its XAML.
    /// </summary>
    public DialogView() => AvaloniaXamlLoader.Load(this);
}
