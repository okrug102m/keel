using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IDialogHost"/> that draws dialogs as overlays instead of windows, which is the working choice
/// where there are no separate windows at all.
/// </summary>
/// <remarks>
/// One registration switches the whole <see cref="IDialogService"/> to overlays; nothing else changes, because
/// a dialog view model only sets its result and does not know what draws it.
/// </remarks>
public sealed class OverlayDialogHost : IDialogHost, IKeelDefault
{
    private readonly IOverlayService _overlays;

    /// <summary>
    /// Creates the host over the overlay service of the application.
    /// </summary>
    public OverlayDialogHost(IOverlayService overlays)
    {
        ArgumentNullException.ThrowIfNull(overlays);

        _overlays = overlays;
    }

    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(dialog);

        return _overlays.ShowAsync<object, object>(
          dialog,
          new OverlayOptions { Modal = true },
          cancellationToken);
    }
}
