using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Services;

/// <summary>
/// Shows a dialog view model in a plain <see cref="Window"/>: the window hosts a <see cref="ContentControl"/>
/// bound to the view model, so the application data template draws the view, and the window closes itself
/// when the view model sets its result.
/// </summary>
public sealed class DialogHost : IDialogHost
{
    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.CompletedTask;
        }

        var window = new WindowView(new ContentControl { Content = dialog })
        {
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

        using var registration = cancellationToken.Register(() => WindowCloser.Close(window));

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
        WindowCloser.Close(window);
    }
}
