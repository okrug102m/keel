using Avalonia.Controls;

namespace AvaloniaApp.Views;

/// <summary>Screen that refuses to be left while it is dirty.</summary>
public partial class DraftView : UserControl
{
    /// <summary>Creates the view from its XAML.</summary>
    public DraftView() => InitializeComponent();
}
