namespace Keel.Services.Lifetime;

/// <summary>
/// One lifecycle of an object the framework creates: the cancel token it hands to the object and the created,
/// pause and destroy hooks, each one running at most once per event and always in the same order.
/// </summary>
/// <remarks>
/// A screen, a dialog, an overlay and a window all need the same four things, so this type is the only place
/// that decides the order: the synchronous hook first, then its asynchronous part, and the token is cancelled
/// only after the asynchronous destroy hook returns. A hook that throws is not swallowed and does not make the
/// next call run the same hook again; the token is still cancelled.
/// </remarks>
internal sealed class ObjectLifetime : IDisposable
{
    private readonly IManagedObject? _managed;
    private readonly IManagedLifetimeObject? _managedLifetime;
    private readonly CancellationTokenSource _source = new();
    private int _created;
    private int _createdAsync;
    private int _paused;
    private int _pausedAsync;
    private int _destroyed;
    private int _cancelled;

    /// <summary>
    /// Creates the lifetime of <paramref name="target"/> and attaches the scope and the token to it when it
    /// accepts them.
    /// </summary>
    /// <param name="target">Object created by the framework.</param>
    /// <param name="services">Scope the object was created from; <c>null</c> when it was created outside.</param>
    public ObjectLifetime(object target, IServiceProvider? services = null)
    {
        ArgumentNullException.ThrowIfNull(target);

        _managed = target as IManagedObject;
        _managedLifetime = target as IManagedLifetimeObject;

        if (services is not null && target is IServiceProviderHost providerHost)
        {
            providerHost.AttachServices(services);
        }

        if (target is ILifetimeHost lifetimeHost)
        {
            lifetimeHost.AttachLifetime(Token);
        }
    }

    /// <summary>
    /// Token of the object; cancelled when it is destroyed or the lifetime is disposed.
    /// </summary>
    public CancellationToken Token => _source.Token;

    /// <summary>
    /// True between <see cref="Pause"/> and <see cref="Resume"/>.
    /// </summary>
    public bool IsPaused => Volatile.Read(ref _paused) == 1;

    /// <summary>
    /// True after <see cref="Destroy"/> or <see cref="DestroyAsync"/> ran.
    /// </summary>
    public bool IsDestroyed => Volatile.Read(ref _destroyed) == 1;

    /// <summary>
    /// Runs the synchronous created hook once.
    /// </summary>
    public void Created()
    {
        if (Interlocked.Exchange(ref _created, 1) != 0)
        {
            return;
        }

        _managed?.OnCreated();
    }

    /// <summary>
    /// Runs both parts of the created hook once, the synchronous part first.
    /// </summary>
    public async Task CreatedAsync()
    {
        Created();

        if (Interlocked.Exchange(ref _createdAsync, 1) != 0)
        {
            return;
        }

        if (_managedLifetime is not null)
        {
            await _managedLifetime.OnCreatedAsync(Token).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Runs the synchronous pause hook once per pause.
    /// </summary>
    /// <returns><c>true</c> when the object moved from resumed to paused.</returns>
    public bool Pause()
    {
        if (IsDestroyed || Interlocked.Exchange(ref _paused, 1) != 0)
        {
            return false;
        }

        _managedLifetime?.OnPause();

        return true;
    }

    /// <summary>
    /// Runs both parts of the pause hook once per pause.
    /// </summary>
    public async Task PauseAsync()
    {
        if (IsDestroyed || !Pause())
        {
            return;
        }

        if (Interlocked.Exchange(ref _pausedAsync, 1) != 0)
        {
            return;
        }

        if (_managedLifetime is not null)
        {
            await _managedLifetime.OnPauseAsync(Token).ConfigureAwait(true);
        }
    }

    /// <summary>
    /// Runs the resume hook once per pause.
    /// </summary>
    /// <returns><c>true</c> when the object moved from paused to resumed.</returns>
    public bool Resume()
    {
        if (IsDestroyed || Interlocked.Exchange(ref _paused, 0) == 0)
        {
            return false;
        }

        _ = Interlocked.Exchange(ref _pausedAsync, 0);

        _managedLifetime?.OnResume();

        return true;
    }

    /// <summary>
    /// Runs the synchronous destroy hook once and cancels the token.
    /// </summary>
    public void Destroy()
    {
        if (Interlocked.Exchange(ref _destroyed, 1) != 0)
        {
            return;
        }

        try
        {
            _managed?.OnDestroy();
        }
        finally
        {
            Cancel();
        }
    }

    /// <summary>
    /// Runs both parts of the destroy hook once and cancels the token after the asynchronous part returns.
    /// </summary>
    public async Task DestroyAsync()
    {
        if (Interlocked.Exchange(ref _destroyed, 1) != 0)
        {
            return;
        }

        try
        {
            _managed?.OnDestroy();

            if (_managedLifetime is not null)
            {
                await _managedLifetime.OnDestroyAsync(Token).ConfigureAwait(true);
            }
        }
        finally
        {
            Cancel();
        }
    }

    /// <summary>
    /// Runs both parts of the destroy hook and releases the token afterwards, whatever the hook does.
    /// </summary>
    public async Task DestroyAndReleaseAsync()
    {
        try
        {
            await DestroyAsync().ConfigureAwait(true);
        }
        finally
        {
            Release();
        }
    }

    /// <summary>
    /// Cancels the token once.
    /// </summary>
    public void Cancel()
    {
        if (Interlocked.Exchange(ref _cancelled, 1) != 0)
        {
            return;
        }

        _source.Cancel();
    }

    /// <summary>
    /// Cancels the token and releases it without running the destroy hooks, for a host that already ran them.
    /// </summary>
    public void Release()
    {
        try
        {
            Cancel();
        }
        finally
        {
            _source.Dispose();
        }
    }

    /// <summary>
    /// Destroys the object and releases the token; the second call does nothing.
    /// </summary>
    public void Dispose()
    {
        try
        {
            Destroy();
        }
        finally
        {
            _source.Dispose();
        }
    }
}
