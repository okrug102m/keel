using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Dialogs;

/// <summary>
/// Resolves the dialog view model from the container and hands it to <see cref="Keel.Abstractions.Views.IDialogHost"/>. The result
/// comes back as a task, so the caller awaits it instead of subscribing to an event.
/// </summary>
/// <remarks>
/// The dialog is resolved by <see cref="Type"/>, which is what makes one path serve the generic
/// <c>ShowAsync&lt;TDialog, TResult&gt;</c> and a dialog named by text through <c>[Dialog]</c>: the scope, the
/// lifetime hooks and the host are the same, only the way the caller names the result differs.
/// </remarks>
public sealed class DialogService : IDialogService
{
    private readonly IServiceScopeFactory _scopes;
    private readonly IDialogHost _host;
    private readonly IDialogTable _dialogs;
    private readonly ITypeFactory _factory;

    /// <summary>
    /// Creates the service over the container that owns the dialogs and the host that draws them.
    /// </summary>
    /// <param name="scopes">Factory that creates the scope the dialog and its dependencies come from.</param>
    /// <param name="host">Host that draws the dialog: a window or an overlay.</param>
    public DialogService(IServiceScopeFactory scopes, IDialogHost host)
      : this(scopes, host, NoDialogs.Instance, TypeFactory.Instance)
    {
    }

    /// <summary>
    /// Creates the service over the container, the host and the dialogs declared with <c>[Dialog]</c>.
    /// </summary>
    /// <param name="scopes">Factory that creates the scope the dialog and its dependencies come from.</param>
    /// <param name="host">Host that draws the dialog: a window or an overlay.</param>
    /// <param name="dialogs">Dialogs of the application; the empty table when it has none.</param>
    public DialogService(IServiceScopeFactory scopes, IDialogHost host, IDialogTable dialogs)
      : this(scopes, host, dialogs, TypeFactory.Instance)
    {
    }

    /// <summary>
    /// Creates the service over the container, the host, the dialogs and the factory that builds a dialog
    /// type known at run time.
    /// </summary>
    /// <param name="scopes">Factory that creates the scope the dialog and its dependencies come from.</param>
    /// <param name="host">Host that draws the dialog: a window or an overlay.</param>
    /// <param name="dialogs">Dialogs of the application; the empty table when it has none.</param>
    /// <param name="factory">Factory for a dialog type the container may not register.</param>
    public DialogService(IServiceScopeFactory scopes, IDialogHost host, IDialogTable dialogs, ITypeFactory factory)
    {
        ArgumentNullException.ThrowIfNull(scopes);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(factory);

        _scopes = scopes;
        _host = host;
        _dialogs = dialogs;
        _factory = factory;
    }

    /// <inheritdoc />
    public async Task<TResult?> ShowAsync<
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog,
      TResult>(
      CancellationToken cancellationToken = default)
      where TDialog : IViewModel, IDialogResultSource<TResult>
    {
        var value = await ShowCoreAsync(typeof(TDialog), cancellationToken).ConfigureAwait(true);

        return value is TResult typed ? typed : default;
    }

    /// <inheritdoc />
    public Task<object?> ShowAsync(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type dialogType,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dialogType);

        return ShowCoreAsync(dialogType, cancellationToken);
    }

    /// <inheritdoc />
    public Task<object?> ShowAsync(string route, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        return _dialogs.TryResolve(route, out var dialogType)
          ? ShowCoreAsync(dialogType, cancellationToken)
          : Task.FromResult<object?>(null);
    }

    private async Task<object?> ShowCoreAsync(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type dialogType,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // A dialog gets its own scope: the scoped services it touches (fragments, messenger, application
        // services) live exactly as long as the window, not as long as the screen that opened it.
        using var scope = _scopes.CreateScope();

        var provider = scope.ServiceProvider;
        var dialog = _factory.Create(dialogType, provider);
        var lifetime = new ObjectLifetime(dialog, provider);

        try
        {
            await lifetime.CreatedAsync().ConfigureAwait(true);

            var host = _host.ShowAsync(dialog, cancellationToken);

            try
            {
                if (dialog is IDialogResultSource source)
                {
                    // A dialog that answered before its host returned must keep that answer even when the
                    // host completed first from the caller's point of view.
                    if (source.Result.IsCompleted
                        || await Task.WhenAny(source.BoxedResult, host).ConfigureAwait(true) == source.BoxedResult
                        || source.Result.IsCompleted)
                    {
                        return await source.BoxedResult.WaitAsync(cancellationToken).ConfigureAwait(true);
                    }

                    DialogResultCompletion.Complete(dialog);
                }

                await host.ConfigureAwait(true);
                return null;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                DialogResultCompletion.Complete(dialog);
                return null;
            }
            finally
            {
                // The result may be set before the window has finished closing; wait for the host too.
                try
                {
                    await host.ConfigureAwait(true);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    // Cancellation of the caller is a null result, not an exception; a foreign cancellation
                    // still propagates.
                }
            }
        }
        finally
        {
            // Always destroy the dialog, even when construction or the host threw. The token is cancelled
            // after the asynchronous hook, so the hook may still use it.
            await lifetime.DestroyAndReleaseAsync().ConfigureAwait(true);
        }
    }
}
