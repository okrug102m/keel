
namespace Keel.Services.Dialogs;

/// <summary>
/// Default <see cref="Keel.Abstractions.Views.IDialogHost"/> of the core package: it has no window to show, so it fails loudly
/// instead of silently returning an empty result. <c>Keel.Avalonia</c> replaces it.
/// </summary>
public sealed class UnsupportedDialogHost : IDialogHost, IKeelDefault
{
    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        throw new NotSupportedException(
          "No dialog host is registered. Reference Keel.Avalonia, or register your own " +
          "IDialogHost before calling IDialogService.ShowAsync.");
    }
}
