using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AvaloniaApp.Views;

public partial class AboutView : UserControl
{
    public AboutView() => InitializeComponent();

    private void CloseClick(object? sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        (TopLevel.GetTopLevel(this) as Window)?.Close();
    }
}
