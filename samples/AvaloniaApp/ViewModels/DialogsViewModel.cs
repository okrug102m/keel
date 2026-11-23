using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Dialog screen: a dialog can be opened by type or by the name its <c>[Dialog]</c> declares, it carries a typed
/// result, and a window is the same view model shown by the window service.
/// </summary>
[View(typeof(DialogsView))]
[Route("dialogs")]
public partial class DialogsViewModel : ViewModel
{
    private readonly IDialogService _dialogs;
    private readonly IWindowService _windows;

    /// <summary>Creates the screen over both services.</summary>
    /// <param name="dialogs">Shows a dialog view model in the host of the application.</param>
    /// <param name="windows">Shows a view model in its own window, where the platform has windows.</param>
    public DialogsViewModel(IDialogService dialogs, IWindowService windows)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(windows);

        _dialogs = dialogs;
        _windows = windows;
        Status = windows.IsSupported
          ? Strings.Get("L0155")
          : Strings.Get("L0158");
    }

    /// <summary>What the last dialog or window did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Typed dialog with a result the screen awaits.</summary>
    [Command]
    private async Task AskByNameAsync(CancellationToken cancellationToken)
    {
        var result = await _dialogs.ShowAsync<GreetingDialogViewModel, string>(cancellationToken).ConfigureAwait(true);

        Status = result == null ? Strings.Get("L0065") : Strings.Format("L2008", result);
    }

    /// <summary>Same dialog, reached by the name of its route.</summary>
    [Command]
    private async Task AskByRouteAsync(CancellationToken cancellationToken)
    {
        var result = await _dialogs.ShowAsync("greeting", cancellationToken).ConfigureAwait(true);

        Status = result == null ? Strings.Get("L0067") : Strings.Format("L2009", result);
    }

    /// <summary>Modeless window with a remembered placement: the second open lands where the user left it.</summary>
    [Command]
    private async Task OpenWindowAsync(CancellationToken cancellationToken)
    {
        if (!_windows.IsSupported)
        {
            Status = Strings.Get("L0159");

            return;
        }

        await _windows
          .ShowAsync<AboutViewModel>(
            new WindowOptions
            {
                Id = "about",
                Width = 420,
                Height = 260,
                RememberPlacement = true,
                Placement = WindowPlacement.CenterOwner,
            },
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0157");
    }

    /// <summary>Modal window sized to its content, with a view model created by the screen.</summary>
    [Command]
    private async Task OpenModalAsync(CancellationToken cancellationToken)
    {
        if (!_windows.IsSupported)
        {
            Status = Strings.Get("L0128");

            return;
        }

        await _windows
          .ShowAsync(
            new BadgeViewModel(Strings.Get("L0328")),
            new WindowOptions { Modal = true, SizeToContent = true, Title = Strings.Get("L0036") },
            cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0127");
    }
}
