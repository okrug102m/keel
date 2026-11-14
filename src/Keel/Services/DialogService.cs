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
    public async Task<TResult?> ShowAsync<
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog,
      TResult>(
      CancellationToken cancellationToken = default)
      where TDialog : DialogViewModel<TResult>
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A dialog gets its own scope: the scoped services it touches (fragments, messenger, application
        // services) live exactly as long as the window, not as long as the screen that opened it.
        var scope = _services.GetService<IServiceScopeFactory>()?.CreateScope();

        try
        {
            var provider = scope?.ServiceProvider ?? _services;
            var dialog = ActivatorUtilities.CreateInstance<TDialog>(provider);

            if (dialog is IServiceProviderHost providerHost)
            {
                providerHost.AttachServices(provider);
            }

            var managed = dialog as IInternalManagedObject;

            try
            {
                managed?.OnCreated();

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
                    // The result may be set before the window has finished closing; wait for the host too.
                    await host.ConfigureAwait(true);
                }
            }
            finally
            {
                // Always destroy the dialog, even when construction or the host threw.
                managed?.OnDestroy();
            }
        }
        finally
        {
            scope?.Dispose();
        }
    }
}
