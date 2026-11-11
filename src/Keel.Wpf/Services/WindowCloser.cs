using System.Windows;

namespace Keel.Services;

/// <summary>
/// Closes a WPF window even when the close request arrives before the window is shown. A direct
/// <see cref="Window.Close"/> before <see cref="FrameworkElement.IsLoaded"/> is a no-op, which used to leave a
/// cancelled dialog open forever; the close is replayed on <see cref="FrameworkElement.Loaded"/> instead.
/// </summary>
internal static class WindowCloser
{
    public static void Close(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (window.Dispatcher.CheckAccess())
        {
            CloseCore(window);
            return;
        }

        _ = window.Dispatcher.InvokeAsync(() => CloseCore(window));
    }

    private static void CloseCore(Window window)
    {
        if (window.IsLoaded)
        {
            window.Close();
            return;
        }

        void loaded(object sender, RoutedEventArgs args)
        {
            _ = sender;
            _ = args;

            window.Loaded -= loaded;
            window.Close();
        }

        window.Loaded += loaded;
    }
}
