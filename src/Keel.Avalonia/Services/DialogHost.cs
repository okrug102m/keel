using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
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
    public async Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime)
        {
            throw new NotSupportedException(
              "This application has no separate windows: register OverlayDialogHost as IDialogHost so dialogs " +
              "are drawn as overlays.");
        }

        var window = new WindowView(new ContentControl { Content = dialog })
        {
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            CanResize = false,
        };

        var closed = new TaskCompletionSource();

        window.Closed += (_, _) => closed.TrySetResult();

        using var registration = cancellationToken.Register(() => WindowCloser.Close(window));

        if (dialog is IDialogResultSource source)
        {
            _ = CloseWhenResultIsSetAsync(source, window);
        }

        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;

        if (owner is not null)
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
        WindowCloser.Close(window);
    }
}
