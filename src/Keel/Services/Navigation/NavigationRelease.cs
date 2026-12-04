namespace Keel.Services.Navigation;

/// <summary>
/// Takes the screens of a stack out of its history and its cache once, in the order they are released, and
/// reports when the release has finished.
/// </summary>
/// <remarks>
/// <para>
/// The order is fixed: the history first, bottom to top, then the screens that only the cache holds, in the
/// order they were cached. A screen that is in both collections is released once. The stack detaches itself
/// from the screen that owns it before any screen goes away, so that screen cannot open another screen while
/// its work area is being torn down.
/// </para>
/// <para>
/// This type only decides who is released and in which order. When and on which thread that happens is the
/// decision of <see cref="NavigationService"/>: the pause and destroy hooks run on the thread that owns the
/// screens, and a release is never started twice.
/// </para>
/// </remarks>
internal sealed class NavigationRelease
{
    private readonly NavigationStack _stack;
    private readonly NavigationCache _cache;
    private readonly Lock _gate;
    private readonly Action? _detachOwner;
    private readonly TaskCompletionSource _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _released;

    /// <param name="stack">History the screens are taken from.</param>
    /// <param name="cache">Cache the screens are taken from.</param>
    /// <param name="gate">Gate shared with both collections.</param>
    /// <param name="detachOwner">
    /// Detaches the stack from the screen that owns it; <c>null</c> for the root stack.
    /// </param>
    public NavigationRelease(NavigationStack stack, NavigationCache cache, Lock gate, Action? detachOwner)
    {
        _stack = stack ?? throw new ArgumentNullException(nameof(stack));
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
        _detachOwner = detachOwner;
    }

    /// <summary>Completes when the release has finished, the asynchronous destroy hooks included.</summary>
    public Task Completion => _completed.Task;

    /// <summary>
    /// Empties both collections and returns every screen once, in release order. The screens keep their
    /// lifetime: pausing and destroying them is the work of the caller.
    /// </summary>
    public List<NavigationElement> DetachAll()
    {
        lock (_gate)
        {
            var elements = _stack.Snapshot();

            foreach (var cached in _cache.DetachAll())
            {
                if (!elements.Contains(cached))
                {
                    elements.Add(cached);
                }
            }

            _stack.Clear();

            return elements;
        }
    }

    /// <summary>Marks a release that has nothing to do as finished.</summary>
    public void Complete() => _completed.TrySetResult();

    /// <summary>
    /// Releases the detached screens: detaches the stack from its owner, then destroys each screen. The second
    /// call does nothing, which keeps a queued release and its inline fallback from running twice.
    /// </summary>
    /// <remarks>
    /// The destroy of a screen starts on the calling thread — the one that owns the screen — but its
    /// asynchronous part may finish later. <see cref="Completion"/> is the point at which every screen is gone,
    /// which is what <see cref="NavigationService.ShutdownAsync"/> awaits.
    /// </remarks>
    public void ReleaseAll(List<NavigationElement> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);

        if (Interlocked.Exchange(ref _released, 1) != 0)
        {
            return;
        }

        List<Task> pending = new(elements.Count);

        try
        {
            try
            {
                _detachOwner?.Invoke();
            }
            catch (Exception exception)
            {
                // The dispatcher action has no caller to return the failure to; the application sink owns it.
                NavigationLifetime.Report(exception);
            }

            foreach (var element in elements)
            {
                // Started, not awaited here: the caller may be the thread the screens live on, and awaiting a
                // hook that needs that thread would deadlock. Completion carries the waiting instead.
                pending.Add(NavigationLifetime.ShutdownElementAsync(element));
            }
        }
        finally
        {
            CompleteWhenFinished(pending);
        }
    }

    /// <summary>
    /// Releases screens without running pause or destroy hooks. Used when the dispatcher accepted the work
    /// but did not execute it in time: the caller is not the owner of those screens.
    /// </summary>
    public void ReleaseAllWithoutHooks(List<NavigationElement> elements, Action<Exception>? report = null)
    {
        ArgumentNullException.ThrowIfNull(elements);

        if (Interlocked.Exchange(ref _released, 1) != 0)
        {
            return;
        }

        try
        {
            try
            {
                _detachOwner?.Invoke();
            }
            catch (Exception exception)
            {
                NavigationLifetime.Report(exception, report);
            }

            foreach (var element in elements)
            {
                NavigationLifetime.ReleaseWithoutHooks(element, report);
            }
        }
        finally
        {
            Complete();
        }
    }

    private void CompleteWhenFinished(List<Task> pending)
    {
        if (pending.Count == 0)
        {
            _completed.TrySetResult();

            return;
        }

        CompleteWhenFinishedAsync(pending).FireAndForget(NavigationLifetime.Report);
    }

    private async Task CompleteWhenFinishedAsync(List<Task> pending)
    {
        try
        {
            await Task.WhenAll(pending).ConfigureAwait(false);
        }
        finally
        {
            _completed.TrySetResult();
        }
    }
}
