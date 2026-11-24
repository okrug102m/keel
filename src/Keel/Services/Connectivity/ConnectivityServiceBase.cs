
namespace Keel.Services.Connectivity;

/// <summary>
/// The part every platform implementation of <see cref="Keel.Abstractions.Services.IConnectivityService"/> shares: it keeps the last state
/// and raises the event only when a callback reports a different one.
/// </summary>
/// <remarks>
/// <para>
/// A platform reports through <see cref="Update"/>; the same answer twice raises nothing, which is the point of
/// the type — <c>NetworkChange</c> repeats a callback for one change, and so does the Android callback.
/// </para>
/// <para>
/// The subscription of the platform starts with the first handler and stops with the last one: a service nobody
/// watches holds no callback alive. The event is raised on the UI thread when the container has a dispatcher:
/// a callback of the platform that arrives on another thread is marshalled through
/// <see cref="Keel.Abstractions.Services.IUiDispatcher"/>, so a handler may change the view model directly. Set
/// <see cref="Keel.Runtime.KeelRuntime.RaisePortEventsOnUiThread"/> to <c>false</c> to keep the thread of the platform.
/// </para>
/// </remarks>
public abstract class ConnectivityServiceBase : IConnectivityService
{
    private readonly object _gate = new();
    private readonly IUiDispatcher? _dispatcher;
    private bool _online;
    private bool _listening;
    private EventHandler<ConnectivityChangedEventArgs>? _handlers;

    /// <summary>
    /// Starts with the state the platform reports before anyone subscribes, so the first read is already correct.
    /// </summary>
    /// <param name="isOnline">The current state, read once at construction.</param>
    protected ConnectivityServiceBase(bool isOnline)
      : this(isOnline, null)
    {
    }

    /// <summary>
    /// Starts with the state the platform reports and raises the event on the UI thread of
    /// <paramref name="dispatcher"/> when the platform calls back elsewhere.
    /// </summary>
    /// <param name="isOnline">The current state, read once at construction.</param>
    /// <param name="dispatcher">Dispatcher of the head; <c>null</c> keeps the thread of the platform.</param>
    protected ConnectivityServiceBase(bool isOnline, IUiDispatcher? dispatcher)
    {
        _online = isOnline;
        _dispatcher = dispatcher;
    }

    /// <inheritdoc />
    public virtual bool IsSupported => true;

    /// <inheritdoc />
    public bool IsOnline
    {
        get
        {
            lock (_gate)
            {
                return _online;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged
    {
        add
        {
            lock (_gate)
            {
                _handlers += value;

                if (_listening)
                {
                    return;
                }

                _listening = true;
            }

            StartListening();
        }
        remove
        {
            lock (_gate)
            {
                _handlers -= value;

                if (!_listening || _handlers is not null)
                {
                    return;
                }

                _listening = false;
            }

            StopListening();
        }
    }

    /// <summary>
    /// Starts the subscription of the platform; called once, when the first handler is added.
    /// </summary>
    protected abstract void StartListening();

    /// <summary>
    /// Stops the subscription of the platform; called once, when the last handler is removed.
    /// </summary>
    protected abstract void StopListening();

    /// <summary>
    /// Reports the state the platform sees; an unchanged answer raises nothing.
    /// </summary>
    /// <param name="isOnline">The state after the callback of the platform.</param>
    protected void Update(bool isOnline)
    {
        EventHandler<ConnectivityChangedEventArgs>? handlers;

        lock (_gate)
        {
            if (_online == isOnline)
            {
                return;
            }

            _online = isOnline;
            handlers = _handlers;
        }

        if (handlers is null)
        {
            return;
        }

        var change = new ConnectivityChangedEventArgs(isOnline);

        if (_dispatcher is not { } dispatcher || !KeelRuntime.RaisePortEventsOnUiThread || dispatcher.IsOnUiThread)
        {
            handlers(this, change);

            return;
        }

        // The state is stored before the hop, so a handler reads the new value even when it runs later.
        dispatcher.Post(() => handlers(this, change));
    }
}
