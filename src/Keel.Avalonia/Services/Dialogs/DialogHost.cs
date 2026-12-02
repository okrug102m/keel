using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;

namespace Keel.Services.Dialogs;

/// <summary>
/// Shows a dialog view model in a plain <see cref="Window"/>: the window hosts a <see cref="ContentControl"/>
/// bound to the view model, so the application data template draws the view, and the window closes itself
/// when the view model sets its result.
/// </summary>
public sealed class DialogHost : IDialogHost, IKeelDefault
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

        window.Closed += (_, _) =>
        {
            closed.TrySetResult();
            DialogResultCompletion.Complete(dialog);
        };

        using var registration = cancellationToken.Register(() => WindowCloser.Close(window));

        if (dialog is IDialogResultSource source)
        {
            _ = CloseWhenResultIsSetAsync(source, window, closed.Task);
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

    private static async Task CloseWhenResultIsSetAsync(IDialogResultSource source, Window window, Task closed)
    {
        // Whichever comes first: a set result closes the window, and a window the user closed ends the wait
        // instead of keeping the dialog and its window alive until the process ends.
        if (await Task.WhenAny(source.Result, closed).ConfigureAwait(true) == source.Result)
        {
            WindowCloser.Close(window);
        }
    }
}
