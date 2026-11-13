using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Default <see cref="IDialogHost"/> of the core package: it has no window to show, so it fails loudly
/// instead of silently returning an empty result. <c>Keel.Wpf</c> and <c>Keel.Avalonia</c> replace it.
/// </summary>
internal sealed class UnsupportedDialogHost : IDialogHost
{
    /// <inheritdoc />
    public Task ShowAsync(object dialog, CancellationToken cancellationToken)
    {
        throw new NotSupportedException(
          "No dialog host is registered. Reference Keel.Wpf or Keel.Avalonia, or register your own " +
          "IDialogHost before calling IDialogService.ShowAsync.");
    }
}
