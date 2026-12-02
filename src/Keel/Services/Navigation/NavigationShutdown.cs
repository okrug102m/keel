namespace Keel.Services.Navigation;

/// <summary>
/// Releases the screens of one stack on the thread that owns them. The gate is taken before the collections
/// are detached, so a navigation already running becomes part of the shutdown instead of adding a screen
/// after it.
/// </summary>
internal sealed class NavigationShutdown
{
    private static readonly TimeSpan ShutdownTimeout = TimeSpan.FromSeconds(5);

    private readonly NavigationGate _gate;
    private readonly NavigationRelease _release;
    private readonly IUiDispatcher _dispatcher;
    private readonly bool _hasOwner;

    public NavigationShutdown(
      NavigationGate gate,
      NavigationRelease release,
      IUiDispatcher dispatcher,
      bool hasOwner)
    {
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _release = release ?? throw new ArgumentNullException(nameof(release));
        _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        _hasOwner = hasOwner;
    }

    public Task Completion => _release.Completion;

    public void Start() => NavigationLifetime.Start(ShutdownCoreAsync());

    public Task ShutdownAsync(CancellationToken cancellationToken) =>
      ShutdownCoreAsync().WaitAsync(cancellationToken);

    /// <summary>
    /// Runs a release callback on the owner thread; a dispatcher that refuses the work is reported and the
    /// callback runs inline so a dead dispatcher cannot keep a screen alive.
    /// </summary>
    public void Post(Action release)
    {
        ArgumentNullException.ThrowIfNull(release);

        if (_dispatcher.IsOnUiThread)
        {
            release();
            return;
        }

        try
        {
            _dispatcher.Post(release);
            return;
        }
        catch (Exception exception)
        {
            NavigationLifetime.Report(exception);
        }

        try
        {
            release();
        }
        catch (Exception exception)
        {
            NavigationLifetime.Report(exception);
        }
    }

    private async Task ShutdownCoreAsync()
    {
        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);

        try
        {
            var elements = _release.DetachAll();

            if (elements.Count == 0 && !_hasOwner)
            {
                _release.Complete();
                return;
            }

            await ReleaseOnOwnerThreadAsync(elements, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ReleaseOnOwnerThreadAsync(
      List<NavigationElement> elements,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_dispatcher.IsOnUiThread)
        {
            try
            {
                await _dispatcher.InvokeAsync(() => _release.ReleaseAll(elements))
                  .WaitAsync(ShutdownTimeout, KeelRuntime.TimeProvider, cancellationToken)
                  .ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // A dispatcher that accepted the work and disappeared must not keep the shutdown waiting:
                // report it and release on this thread, the same fallback as a dispatcher that refused.
                NavigationLifetime.Report(exception);
            }
        }

        // The call is idempotent: it is the release when the dispatcher did not run it, and a no-op when it did.
        _release.ReleaseAll(elements);

        await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}
