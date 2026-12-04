

namespace Keel.Models.Common;

/// <summary>
/// <see cref="Keel.Models.Common.BusyState"/> of an operation that produces a value: the busy flag and the error stay the same,
/// and the last successful result is kept next to them, so a view shows the previous data while a refresh
/// runs and keeps it when the refresh fails.
/// </summary>
/// <remarks>
/// The value is replaced only by a successful run: a failure or a cancellation leaves it untouched, which is
/// what a list, a profile or a chart needs instead of an empty screen with an error message. The value is
/// published before <see cref="Keel.Models.Common.BusyState.IsBusy"/> goes down, so a handler of the busy flag already sees the
/// result of the run it describes. The error text comes from the same formatter as <see cref="Keel.Models.Common.BusyState"/>,
/// and <c>[DependsOn]</c> on this property sees <see cref="Keel.Models.Common.BusyState.IsBusy"/>, <see cref="Keel.Models.Common.BusyState.Error"/>,
/// <see cref="Value"/> and the rest.
/// </remarks>
/// <example>
/// <code>
/// public AsyncState&lt;IReadOnlyList&lt;Order&gt;&gt; Orders { get; } = new();
///
/// [Command]
/// private Task LoadAsync(CancellationToken token) =&gt;
///     Orders.RunAsync(async inner =&gt; await api.LoadAsync(inner), token);
///
/// // While a refresh runs the view still shows Orders.Value; a failure only sets Orders.Error.
/// </code>
/// </example>
/// <typeparam name="T">Type of the value the operation produces.</typeparam>
public sealed class AsyncState<T> : BusyState
{
    private T? _value;
    private bool _hasValue;
    private DateTimeOffset? _updatedAt;
    private int _run;

    /// <summary>
    /// Creates the state with the same two hooks as <see cref="Keel.Models.Common.BusyState"/>: an error formatter and a
    /// receiver for logging.
    /// </summary>
    /// <param name="errorText">Turns a failure into the text of <see cref="Keel.Models.Common.BusyState.Error"/>.</param>
    /// <param name="onError">Receives every failure before it becomes the error text.</param>
    public AsyncState(Func<Exception, string>? errorText = null, Action<Exception>? onError = null)
      : base(errorText, onError)
    {
    }

    /// <summary>
    /// Last value the operation produced successfully; <c>default</c> until the first success.
    /// </summary>
    public T? Value
    {
        get => _value;
        private set => SetProperty(ref _value, value);
    }

    /// <summary>
    /// True once the operation produced a value, so a view can tell "empty" from "not loaded yet".
    /// </summary>
    public bool HasValue
    {
        get => _hasValue;
        private set => SetProperty(ref _hasValue, value);
    }

    /// <summary>
    /// Moment of the last successful run, or <c>null</c> before the first one.
    /// </summary>
    public DateTimeOffset? UpdatedAt
    {
        get => _updatedAt;
        private set => SetProperty(ref _updatedAt, value);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> and keeps its result when it succeeds; a cancellation is not an
    /// error and a failure keeps the previous <see cref="Value"/>.
    /// </summary>
    /// <returns>
    /// <c>true</c> when the operation completed and its value was published; a stale run that completed after
    /// a newer one started answers <c>false</c>.
    /// </returns>
    public async Task<bool> RunAsync(
      Func<CancellationToken, Task<T>> operation,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        var run = Interlocked.Increment(ref _run);
        var published = false;

        var succeeded = await RunAsync(
          async token =>
          {
              var value = await operation(token).ConfigureAwait(true);

              // Only the latest started run publishes: a slower earlier run must not replace a newer value.
              if (run == Volatile.Read(ref _run))
              {
                  Value = value;
                  HasValue = true;
                  UpdatedAt = KeelRuntime.TimeProvider.GetUtcNow();
                  published = true;
              }
          },
          cancellationToken).ConfigureAwait(true);

        return succeeded && published;
    }

    /// <summary>
    /// Drops the value, its timestamp and the error: the state is back to "never loaded".
    /// </summary>
    public void Clear()
    {
        _ = Interlocked.Increment(ref _run);
        ClearError();
        Value = default;
        HasValue = false;
        UpdatedAt = null;
    }
}
