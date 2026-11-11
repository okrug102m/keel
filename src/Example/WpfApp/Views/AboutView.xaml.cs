using System.Windows;
using System.Windows.Controls;

namespace WpfApp.Views;

public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
    }

    private void CloseClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        Window.GetWindow(this)?.Close();
    }
}
