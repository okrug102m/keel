using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// Resolves the dialog view model from the container and hands it to <see cref="IDialogHost"/>. The result
/// comes back as a task, so the caller awaits it instead of subscribing to an event.
/// </summary>
public sealed class DialogService : IDialogService
{
    private readonly IServiceProvider _services;
    private readonly IDialogHost _host;

    /// <summary>
    /// Creates the service over the container that owns the dialogs and the host that draws them.
    /// </summary>
    public DialogService(IServiceProvider services, IDialogHost host)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(host);

        _services = services;
        _host = host;
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog, TResult>(
      CancellationToken cancellationToken = default)
      where TDialog : DialogViewModel<TResult>
    {
        var dialog = ActivatorUtilities.CreateInstance<TDialog>(_services);
        var host = _host.ShowAsync(dialog, cancellationToken);

        try
        {
            return await dialog.Result.WaitAsync(cancellationToken).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return default;
        }
        finally
        {
            await host.ConfigureAwait(true);
        }
    }
}
