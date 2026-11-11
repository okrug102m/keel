using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;
using Keel.Abstractions;

namespace Keel.Avalonia.Services;

/// <summary>
/// Shows a dialog view model in a plain <see cref="Window"/>: the window hosts a <see cref="ContentControl"/>
/// bound to the view model, so the application data template draws the view, and the window closes itself
/// when the view model sets its result.
/// </summary>
public sealed class AvaloniaDialogHost : IDialogHost
{
    /// <inheritdoc />
    public async Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        var window = new Window
        {
            Content = new ContentControl { Content = dialog },
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            CanResize = false,
        };

        var closed = new TaskCompletionSource();

        window.Closed += (_, _) => closed.TrySetResult();

        using var registration = cancellationToken.Register(() => Dispatcher.UIThread.Post(() => Close(window)));

        if (dialog is IDialogResultSource source)
        {
            _ = CloseWhenResultIsSetAsync(source, window);
        }

        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (owner != null)
        {
            await window.ShowDialog(owner).ConfigureAwait(true);
        }
        else
        {
            window.Show();
            await closed.Task.ConfigureAwait(true);
        }
    }

    private static async Task CloseWhenResultIsSetAsync(IDialogResultSource source, Window window)
    {
        await source.Result.ConfigureAwait(true);
        Close(window);
    }

    private static void Close(Window window)
    {
        if (!Dispatcher.UIThread.CheckAccess())
        {
            Dispatcher.UIThread.Post(() => Close(window));
            return;
        }

        window.Close();
    }
}
