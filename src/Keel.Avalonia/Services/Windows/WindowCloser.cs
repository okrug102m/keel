using Avalonia.Controls;
using Avalonia.Threading;


namespace Keel.Services.Windows;

/// <summary>
/// Closes an Avalonia window even when the close request arrives before the window is opened. The close is
/// replayed on the <c>Opened</c> event instead, so a cancelled dialog cannot stay open forever.
/// </summary>
internal static class WindowCloser
{
    public static void Close(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (Dispatcher.UIThread.CheckAccess())
        {
            CloseCore(window);
            return;
        }

        Dispatcher.UIThread.Post(() => CloseCore(window));
    }

    private static void CloseCore(Window window)
    {
        if (window.IsVisible)
        {
            window.Close();
            return;
        }

        void opened(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;

            window.Opened -= opened;
            window.Close();
        }

        window.Opened += opened;
    }
}
