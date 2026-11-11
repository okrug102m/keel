namespace Keel.Services;

/// <summary>
/// Runs an action once after the calls stop. Every new call pushes the deadline back, which is what a
/// search box needs: one request after the user pauses instead of one per keystroke.
/// </summary>
/// <example>
/// <code>
/// private readonly Debouncer search = new();
///
/// [Observable]
/// [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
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
    private bool _disposed;

    /// <summary>
    /// Creates a debouncer on <paramref name="timeProvider"/> or, by default, on the system clock.
    /// </summary>
    public Debouncer(TimeProvider? timeProvider = null)
    {
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    /// <summary>
    /// Schedules <paramref name="action"/> after <paramref name="delay"/> and drops the previous one.
    /// </summary>
    public void Debounce(TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentOutOfRangeException.ThrowIfLessThan(delay, TimeSpan.Zero);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            _timer?.Dispose();
            _timer = _timeProvider.CreateTimer(
              _ =>
              {
                  lock (_gate)
                  {
                      _timer?.Dispose();
                      _timer = null;
                  }

                  action();
              },
              null,
              delay,
              Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// Drops the pending action without running it.
    /// </summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _timer?.Dispose();
            _timer = null;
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
            _timer?.Dispose();
            _timer = null;
        }
    }
}
