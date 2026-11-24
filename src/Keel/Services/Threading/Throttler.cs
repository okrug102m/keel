
namespace Keel.Services.Threading;

/// <summary>
/// Runs the first call and then ignores the rest until the interval passes, which is what a refresh button
/// or a scroll handler needs: at most one run per interval, no timer to manage.
/// </summary>
public sealed class Throttler
{
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private DateTimeOffset _nextAllowed = DateTimeOffset.MinValue;

    /// <summary>
    /// Creates a throttler on <paramref name="timeProvider"/> or, by default, on the system clock.
    /// </summary>
    public Throttler(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? KeelRuntime.TimeProvider;
    }

    /// <summary>
    /// Runs <paramref name="action"/> when the interval has passed since the last run.
    /// </summary>
    /// <returns><c>true</c> when the action ran.</returns>
    public bool Throttle(TimeSpan interval, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfLessThan(interval, TimeSpan.Zero);

        var now = _timeProvider.GetUtcNow();

        lock (_gate)
        {
            if (now < _nextAllowed)
            {
                return false;
            }

            _nextAllowed = now + interval;
        }

        action();
        return true;
    }
}
