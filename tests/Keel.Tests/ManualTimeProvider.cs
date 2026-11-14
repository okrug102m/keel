namespace Keel.Tests;

/// <summary>
/// Clock whose timers fire only when the test says so, which keeps a debounce or a throttle test free of
/// sleeps and of the timing races they bring.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly List<Timer> _timers = [];
    private DateTimeOffset _now = Start;

    public override DateTimeOffset GetUtcNow() => _now;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        ArgumentNullException.ThrowIfNull(callback);

        var timer = new Timer(this, callback, state);
        _timers.Add(timer);
        timer.Change(dueTime, period);

        return timer;
    }

    /// <summary>
    /// Moves the clock forward and fires every timer whose deadline has passed.
    /// </summary>
    public void Advance(TimeSpan by)
    {
        _now += by;

        foreach (var timer in _timers.ToArray())
        {
            timer.FireDue(_now);
        }
    }

    private sealed class Timer : ITimer
    {
        private readonly ManualTimeProvider _owner;
        private readonly TimerCallback _callback;
        private readonly object? _state;
        private DateTimeOffset? _due;
        private TimeSpan _period = Timeout.InfiniteTimeSpan;
        private bool _disposed;

        public Timer(ManualTimeProvider owner, TimerCallback callback, object? state)
        {
            _owner = owner;
            _callback = callback;
            _state = state;
        }

        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            _period = period;
            _due = dueTime == Timeout.InfiniteTimeSpan ? null : _owner._now + dueTime;

            return true;
        }

        public void Dispose() => _disposed = true;

        public ValueTask DisposeAsync()
        {
            Dispose();

            return default;
        }

        public void FireDue(DateTimeOffset now)
        {
            while (!_disposed && _due is { } due && due <= now)
            {
                _due = _period > TimeSpan.Zero && _period != Timeout.InfiniteTimeSpan ? due + _period : null;
                _callback(_state);
            }
        }
    }
}
