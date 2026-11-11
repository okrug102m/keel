using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Keel.Abstractions;

namespace Keel.Wpf.Services;

/// <summary>
/// Shows a dialog view model in a plain <see cref="Window"/>: the window hosts a <see cref="ContentControl"/>
/// bound to the view model, so the application data template draws the view, and the window closes itself
/// when the view model sets its result.
/// </summary>
public sealed class WpfDialogHost : IDialogHost
{
    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        var window = new Window
        {
            Content = new ContentControl { Content = dialog },
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            ShowInTaskbar = false,
        };

        var owner = Application.Current?.MainWindow;

        if (owner is { IsLoaded: true })
        {
            window.Owner = owner;
            window.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }

        var closed = new TaskCompletionSource();

        window.Closed += (_, _) => closed.TrySetResult();

        using var registration = cancellationToken.Register(() => Close(window));

        if (dialog is IDialogResultSource source)
        {
            _ = CloseWhenResultIsSetAsync(source, window);
        }

        // ShowDialog pumps the message loop, so the hooks above run while the window is open.
        window.ShowDialog();

        return closed.Task;
    }

    private static async Task CloseWhenResultIsSetAsync(IDialogResultSource source, Window window)
    {
        await source.Result.ConfigureAwait(true);
        Close(window);
    }

    private static void Close(Window window)
    {
        if (!window.Dispatcher.CheckAccess())
        {
            window.Dispatcher.Invoke(() => Close(window), DispatcherPriority.Normal);
            return;
        }

        if (window.IsLoaded)
        {
            window.Close();
        }
    }
}
