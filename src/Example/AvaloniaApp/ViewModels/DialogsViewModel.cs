using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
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
          ? "Окна доступны: диалоги можно показывать и окном, и оверлеем."
          : "Окон на этой платформе нет: диалоги идут оверлеями, а IWindowService сообщает IsSupported = false.";
    }

    /// <summary>What the last dialog or window did.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Typed dialog with a result the screen awaits.</summary>
    [Command]
    private async Task AskByNameAsync(CancellationToken cancellationToken)
    {
        var result = await _dialogs.ShowAsync<GreetingDialogViewModel, string>(cancellationToken).ConfigureAwait(true);

        Status = result == null ? "Диалог закрыт без результата." : $"Диалог вернул: «{result}».";
    }

    /// <summary>Same dialog, reached by the name of its route.</summary>
    [Command]
    private async Task AskByRouteAsync(CancellationToken cancellationToken)
    {
        var result = await _dialogs.ShowAsync("greeting", cancellationToken).ConfigureAwait(true);

        Status = result == null ? "Диалог по имени закрыт без результата." : $"Диалог по имени вернул: «{result}».";
    }

    /// <summary>Modeless window with a remembered placement: the second open lands where the user left it.</summary>
    [Command]
    private async Task OpenWindowAsync(CancellationToken cancellationToken)
    {
        if (!_windows.IsSupported)
        {
            Status = "Окон нет: показал бы оверлей. Это и есть проверка IsSupported.";

            return;
        }

        await _windows
          .ShowAsync<AboutViewModel>(
            new WindowOptions
            {
                Id = "about",
                Title = "О программе",
                Width = 420,
                Height = 260,
                RememberPlacement = true,
                Placement = WindowPlacement.CenterOwner,
            },
            cancellationToken)
          .ConfigureAwait(true);

        Status = "Окно закрыто; размер и место запомнены.";
    }

    /// <summary>Modal window sized to its content, with a view model created by the screen.</summary>
    [Command]
    private async Task OpenModalAsync(CancellationToken cancellationToken)
    {
        if (!_windows.IsSupported)
        {
            Status = "На этой платформе модальное окно недоступно — используйте оверлей.";

            return;
        }

        await _windows
          .ShowAsync(
            new BadgeViewModel("модальное окно"),
            new WindowOptions { Modal = true, SizeToContent = true, Title = "Бейдж" },
            cancellationToken)
          .ConfigureAwait(true);

        Status = "Модальное окно закрыто.";
    }
}
