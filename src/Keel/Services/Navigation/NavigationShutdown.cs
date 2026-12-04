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
        var report = KeelRuntime.UnhandledError;

        await _gate.WaitAsync(CancellationToken.None).ConfigureAwait(false);

        try
        {
            var elements = _release.DetachAll();

            if (elements.Count == 0 && !_hasOwner)
            {
                _release.Complete();
                return;
            }

            await ReleaseOnOwnerThreadAsync(elements, report, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task ReleaseOnOwnerThreadAsync(
      List<NavigationElement> elements,
      Action<Exception>? report,
      CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_dispatcher.IsOnUiThread)
        {
            _release.ReleaseAll(elements);
            await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);

            return;
        }

        Task posted;

        try
        {
            posted = _dispatcher.InvokeAsync(() => _release.ReleaseAll(elements));
        }
        catch (Exception exception)
        {
            // The dispatcher refused the work: the documented fallback releases inline.
            NavigationLifetime.Report(exception, report);
            _release.ReleaseAll(elements);
            await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);

            return;
        }

        try
        {
            await posted.WaitAsync(ShutdownTimeout, KeelRuntime.TimeProvider, cancellationToken)
              .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (TimeoutException)
        {
            // The dispatcher accepted the work but did not run it. It may be gone, so the caller must not
            // run pause or destroy on screens it does not own; the queued release stays queued and no-ops.
            var timeout = new TimeoutException(
              $"Screens were not destroyed: the dispatcher did not run the release within {ShutdownTimeout.TotalSeconds} seconds.");
            NavigationLifetime.Report(timeout, report);
            _release.ReleaseAllWithoutHooks(elements, report);
            await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);

            return;
        }
        catch (Exception exception)
        {
            // The dispatcher accepted the work and then failed. Treat it as unavailable for the owner thread:
            // hooks must not move to the caller.
            NavigationLifetime.Report(exception, report);
            _release.ReleaseAllWithoutHooks(elements, report);
            await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);

            return;
        }

        await _release.Completion.WaitAsync(cancellationToken).ConfigureAwait(false);
    }
}
