
namespace Keel.Services.Threading;

/// <summary>
/// Runs an action once after the calls stop. Every new call pushes the deadline back, which is what a
/// search box needs: one request after the user pauses instead of one per keystroke.
/// </summary>
/// <remarks>
/// The action runs where it was scheduled: the call site and its thread are remembered, so a handler that
/// updates a binding still runs on the UI thread instead of the timer thread the provider uses.
/// </remarks>
/// <example>
/// <code>
/// private readonly Debouncer search = new();
///
/// [Observable]
/// [Notifies(nameof(SearchCommand))]
/// public partial string? Query { get; set; }
///
/// partial void OnQueryChanged(string? value) => search.Debounce(TimeSpan.FromMilliseconds(300), OnSearch);
/// </code>
/// </example>
public sealed class Debouncer : IDisposable
{
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private ITimer? _timer;
    private Action? _pending;
    private SynchronizationContext? _context;
    private bool _disposed;

    /// <summary>
    /// Creates a debouncer on <paramref name="timeProvider"/> or, by default, on the system clock.
    /// </summary>
    public Debouncer(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? KeelRuntime.TimeProvider;
    }

    /// <summary>
    /// Schedules <paramref name="action"/> after <paramref name="delay"/> and drops the previous one.
    /// </summary>
    public void Debounce(TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        // The context of the calling thread: the timer fires in the pool, but the action must return to where
        // it was scheduled, otherwise the binding update arrives from a foreign thread.
        var context = SynchronizationContext.Current;

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _pending = action;
            _context = context;

            // One timer for the lifetime: a repeated call only moves the deadline instead of creating an object.
            _timer ??= _timeProvider.CreateTimer(
              static state => ((Debouncer)state!).RunPending(),
              this,
              Timeout.InfiniteTimeSpan,
              Timeout.InfiniteTimeSpan);

            _timer.Change(delay, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// Drops the pending action without running it.
    /// </summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _pending = null;
            _context = null;
            _timer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _pending = null;
            _context = null;
            _timer?.Dispose();
            _timer = null;
        }
    }

    private void RunPending()
    {
        Action? action;
        SynchronizationContext? context;

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            action = _pending;
            context = _context;
            _pending = null;
            _context = null;
        }

        if (action is null)
        {
            return;
        }

        if (context is null || context == SynchronizationContext.Current)
        {
            action();
            return;
        }

        context.Post(static state => ((Call)state!).Run(), new Call(action));
    }

    /// <summary>
    /// The pair of an action and its calling context, so that <see cref="SynchronizationContext.Post"/> does
    /// not capture a closure.
    /// </summary>
    private sealed class Call
    {
        private readonly Action _action;

        public Call(Action action)
        {
            _action = action;
        }

        public void Run() => _action();
    }
}
