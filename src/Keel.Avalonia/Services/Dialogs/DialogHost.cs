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
    private readonly IUiDispatcher _dispatcher;
    private readonly bool? _supported;

    /// <summary>Creates the host for the current Avalonia application.</summary>
    public DialogHost()
      : this(new UiDispatcher(), supported: null)
    {
    }

    /// <summary>Creates the host with the dispatcher that owns the windows.</summary>
    public DialogHost(IUiDispatcher dispatcher)
      : this(dispatcher, supported: null)
    {
    }

    internal DialogHost(IUiDispatcher dispatcher, bool? supported)
    {
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _supported = supported;
    }

    /// <inheritdoc />
    public async Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        if (cancellationToken.IsCancellationRequested)
        {
            return;
        }

        var supported = _supported
          ?? Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime;

        if (!supported)
        {
            throw new NotSupportedException(
              "This application has no separate windows: register OverlayDialogHost as IDialogHost so dialogs " +
              "are drawn as overlays.");
        }

        var closed = new TaskCompletionSource();

        var window = await _dispatcher.InvokeAsync(() =>
        {
            var created = new WindowView(new ContentControl { Content = dialog })
            {
                SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                CanResize = false,
            };

            created.Closed += (_, _) =>
            {
                closed.TrySetResult();
                DialogResultCompletion.Complete(dialog);
            };

            return created;
        }).ConfigureAwait(true);

        using var registration = cancellationToken.Register(() => WindowCloser.Close(window));

        if (dialog is IDialogResultSource source)
        {
            _ = CloseWhenResultIsSetAsync(source, window, closed.Task);
        }

        var owner = await _dispatcher.InvokeAsync(
          () => (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow)
          .ConfigureAwait(true);

        if (owner is not null)
        {
            await _dispatcher.InvokeAsync(() => window.ShowDialog(owner)).ConfigureAwait(true);
        }
        else
        {
            await _dispatcher.InvokeAsync(() =>
            {
                window.Show();

                return closed.Task;
            }).ConfigureAwait(true);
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
