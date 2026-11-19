using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// The part every platform implementation of <see cref="IConnectivityService"/> shares: it keeps the last state
/// and raises the event only when a callback reports a different one.
/// </summary>
/// <remarks>
/// <para>
/// A platform reports through <see cref="Update"/>; the same answer twice raises nothing, which is the point of
/// the type — <c>NetworkChange</c> repeats a callback for one change, and so does the Android callback.
/// </para>
/// <para>
/// The subscription of the platform starts with the first handler and stops with the last one: a service nobody
/// watches holds no callback alive. The event is raised on the thread of the platform callback, after the state
/// is stored, so a handler reads the new value through <see cref="IsOnline"/> or from the arguments.
/// </para>
/// </remarks>
public abstract class ConnectivityServiceBase : IConnectivityService
{
    private readonly object _gate = new();
    private bool _online;
    private bool _listening;
    private EventHandler<ConnectivityChangedEventArgs>? _handlers;

    /// <summary>
    /// Starts with the state the platform reports before anyone subscribes, so the first read is already correct.
    /// </summary>
    /// <param name="isOnline">The current state, read once at construction.</param>
    protected ConnectivityServiceBase(bool isOnline) => _online = isOnline;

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

        handlers?.Invoke(this, new ConnectivityChangedEventArgs(isOnline));
    }
}
