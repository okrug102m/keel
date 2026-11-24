
namespace Keel.Services.Sessions;

/// <summary>
/// The state machine every implementation of <see cref="Keel.Abstractions.Services.IBackgroundSession"/> shares: the running flag, one
/// transition at a time, the update of a repeated start and the report of a stop the platform caused.
/// </summary>
/// <remarks>
/// <para>
/// The platform part overrides <see cref="StartCoreAsync"/>, <see cref="UpdateCoreAsync"/> and
/// <see cref="StopCoreAsync"/>; everything a caller sees — the idempotent start, the harmless stop, the event
/// with its reason — lives here, is compiled for every head and is tested without Android.
/// </para>
/// <para>
/// Transitions are serialised, so a start and a stop that arrive together do not interleave: the platform sees
/// one call after the other. The event is raised outside the lock, after the state is stored, so a handler
/// reads <see cref="IsRunning"/> = <c>false</c> and may start a new session. It arrives on the UI thread when
/// the container has a dispatcher: a report of the platform from another thread is marshalled through
/// <see cref="Keel.Abstractions.Services.IUiDispatcher"/>, so a handler may change the view model directly. Set
/// <see cref="Keel.Runtime.KeelRuntime.RaisePortEventsOnUiThread"/> to <c>false</c> to keep the thread of the platform.
/// </para>
/// <para>
/// A platform reports a stop it did not receive from the application through <see cref="ReportStopped"/>: a
/// service killed by the system, a permission taken away, the time limit of the service type. A report while
/// the application is stopping the session itself is ignored, because that stop is not news.
/// </para>
/// </remarks>
public abstract class BackgroundSessionBase : IBackgroundSession, IDisposable
{
    private readonly object _gate = new();
    private readonly SemaphoreSlim _transition = new(1, 1);
    private readonly IUiDispatcher? _dispatcher;
    private EventHandler<BackgroundSessionStoppedEventArgs>? _stopped;
    private bool _running;
    private bool _starting;
    private bool _stopping;
    private bool _stoppedDuringStart;

    /// <summary>
    /// Creates the state machine without a dispatcher, so the event keeps the thread of the platform.
    /// </summary>
    protected BackgroundSessionBase()
      : this(null)
    {
    }

    /// <summary>
    /// Creates the state machine over <paramref name="dispatcher"/>, which raises the event on the UI thread
    /// when the platform reports a stop from another thread.
    /// </summary>
    /// <param name="dispatcher">Dispatcher of the head; <c>null</c> keeps the thread of the platform.</param>
    protected BackgroundSessionBase(IUiDispatcher? dispatcher) => _dispatcher = dispatcher;

    /// <inheritdoc />
    public virtual bool IsSupported => true;

    /// <inheritdoc />
    public bool IsRunning
    {
        get
        {
            lock (_gate)
            {
                return _running;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<BackgroundSessionStoppedEventArgs>? Stopped
    {
        add
        {
            lock (_gate)
            {
                _stopped += value;
            }
        }
        remove
        {
            lock (_gate)
            {
                _stopped -= value;
            }
        }
    }

    /// <inheritdoc />
    public async Task<bool> StartAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return false;
        }

        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (IsRunning)
            {
                await UpdateCoreAsync(request, cancellationToken).ConfigureAwait(false);

                // The platform may have ended the session while applying the new request.
                return IsRunning;
            }

            lock (_gate)
            {
                _starting = true;
                _stoppedDuringStart = false;
            }

            bool started;

            try
            {
                started = await StartCoreAsync(request, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    _starting = false;
                }
            }

            if (!started)
            {
                return false;
            }

            lock (_gate)
            {
                if (_stoppedDuringStart)
                {
                    _stoppedDuringStart = false;

                    return false;
                }

                _running = true;
            }

            return true;
        }
        finally
        {
            _transition.Release();
        }
    }

    /// <inheritdoc />
    public async Task StopAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return;
        }

        await _transition.WaitAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            if (!IsRunning)
            {
                return;
            }

            lock (_gate)
            {
                _stopping = true;
            }

            try
            {
                await StopCoreAsync(cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                lock (_gate)
                {
                    _stopping = false;
                    _running = false;
                }
            }
        }
        finally
        {
            _transition.Release();
        }
    }

    /// <summary>
    /// Releases the lock that serialises the transitions; the container disposes a singleton session with the
    /// provider, so an application does not call this itself.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _transition.Dispose();
    }

    /// <summary>
    /// Starts the session on the platform.
    /// </summary>
    /// <param name="request">The request of the caller.</param>
    /// <param name="cancellationToken">Cancels the wait for the platform.</param>
    /// <returns><c>true</c> when the platform accepted the session.</returns>
    protected abstract Task<bool> StartCoreAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken);

    /// <summary>
    /// Applies a new request to a session that is already running; by default the platform keeps the first one.
    /// </summary>
    /// <param name="request">The new request of the caller.</param>
    /// <param name="cancellationToken">Cancels the wait for the platform.</param>
    /// <returns>A task that completes when the platform has the new request.</returns>
    protected virtual Task UpdateCoreAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Ends the session on the platform.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait for the platform.</param>
    /// <returns>A task that completes when the platform has released the session.</returns>
    protected abstract Task StopCoreAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Reports a stop the platform caused: the session turns to not running and the reason reaches the
    /// application. A report that arrives while the application is starting or stopping the session is folded
    /// into that transition instead of raising a second signal. The event runs on the UI thread when the head
    /// registered a dispatcher and the platform reported from another thread.
    /// </summary>
    /// <param name="reason">Why the platform ended the session.</param>
    /// <param name="message">Text of the platform for the log; <c>null</c> when it has none.</param>
    protected void ReportStopped(BackgroundSessionStopReason reason, string? message = null)
    {
        EventHandler<BackgroundSessionStoppedEventArgs>? handlers;

        lock (_gate)
        {
            if (_stopping)
            {
                return;
            }

            if (_starting)
            {
                _stoppedDuringStart = true;
            }
            else if (!_running)
            {
                // The system repeats the end of a service, and a closed session must not report twice.
                return;
            }

            _running = false;
            handlers = _stopped;
        }

        if (handlers is null)
        {
            return;
        }

        var stop = new BackgroundSessionStoppedEventArgs(reason, message);

        if (_dispatcher is not { } dispatcher || !KeelRuntime.RaisePortEventsOnUiThread || dispatcher.IsOnUiThread)
        {
            handlers(this, stop);

            return;
        }

        // The state is stored before the hop, so a handler reads IsRunning = false even when it runs later.
        dispatcher.Post(() => handlers(this, stop));
    }
}
