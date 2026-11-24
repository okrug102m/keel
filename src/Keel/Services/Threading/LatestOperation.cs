
namespace Keel.Services.Threading;

/// <summary>
/// Runs one operation at a time and cancels the previous one when a new one starts, which is what a search
/// box, a tab switch or a filter needs: only the latest request may finish, the older ones are dropped.
/// </summary>
/// <remarks>
/// <para>
/// A cancelled run is not a failure and is not reported; a run that finishes after a newer one started does
/// not clear <see cref="IsRunning"/> and does not touch <see cref="Completion"/>. Any other exception is
/// handed to the constructor delegate and, when there is none, to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>.
/// </para>
/// <para>
/// <see cref="RunAsync"/> returns the task of the started run and never faults: awaiting it tells when the
/// run finished, not whether it succeeded. <see cref="Run"/> is the same without awaiting.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// private readonly LatestOperation search = new();
///
/// partial void OnQueryChanged(string? value) =>
///     search.Run(token => LoadAsync(value, token));
/// </code>
/// </example>
public sealed class LatestOperation : IDisposable
{
    private readonly Action<Exception>? _onError;
    private readonly object _gate = new();
    private CancellationTokenSource? _cancellation;
    private Task _completion = Task.CompletedTask;
    private bool _disposed;

    /// <summary>
    /// Creates the operation with an optional error handler.
    /// </summary>
    /// <param name="onError">
    /// Receives a failure of the latest run; <c>null</c> sends it to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>.
    /// </param>
    public LatestOperation(Action<Exception>? onError = null)
    {
        _onError = onError;
    }

    /// <summary>
    /// True while the latest run is not finished.
    /// </summary>
    public bool IsRunning { get; private set; }

    /// <summary>
    /// Task of the latest run; completes when it finishes for any reason.
    /// </summary>
    public Task Completion
    {
        get
        {
            lock (_gate)
            {
                return _completion;
            }
        }
    }

    /// <summary>
    /// Starts <paramref name="operation"/> and cancels the run that was in flight.
    /// </summary>
    /// <returns>The task of the started run; it never faults.</returns>
    public Task RunAsync(Func<CancellationToken, Task> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            // The previous run is cancelled but not disposed here: its own run disposes its CTS
            // when it finishes, otherwise the token would die under a running operation.
            _cancellation?.Cancel();

            var cancellation = new CancellationTokenSource();
            _cancellation = cancellation;
            IsRunning = true;

            var completion = RunAsyncCore(operation, cancellation);
            _completion = completion;

            return completion;
        }
    }

    /// <summary>
    /// Same as <see cref="RunAsync"/> without awaiting: the run is observed, so nothing is lost.
    /// </summary>
    public void Run(Func<CancellationToken, Task> operation) => _ = RunAsync(operation);

    /// <summary>
    /// Cancels the run in flight; does nothing when no run is active.
    /// </summary>
    public void Cancel()
    {
        lock (_gate)
        {
            _cancellation?.Cancel();
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        GC.SuppressFinalize(this);

        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _cancellation?.Cancel();
            _cancellation = null;
        }
    }

    private async Task RunAsyncCore(Func<CancellationToken, Task> operation, CancellationTokenSource cancellation)
    {
        try
        {
            await operation(cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // A cancelled run is not an error: the next one took its place, or the operation was cancelled.
        }
        catch (Exception exception)
        {
            Report(exception);
        }
        finally
        {
            lock (_gate)
            {
                // A stale completion does not touch the state of the new run.
                if (ReferenceEquals(_cancellation, cancellation))
                {
                    _cancellation = null;
                    IsRunning = false;
                }
            }

            cancellation.Dispose();
        }
    }

    /// <summary>
    /// Hands the error to the subscriber or, without one, to the single sink of the application.
    /// </summary>
    private void Report(Exception exception)
    {
        try
        {
            if (_onError is { } handler)
            {
                handler(exception);
                return;
            }

            KeelRuntime.UnhandledError?.Invoke(exception);
        }
        catch (Exception)
        {
            // A failure of the sink must not replace the original error of the operation.
        }
    }
}
