namespace Keel.Models;

/// <summary>
/// Busy and error state of one operation, usually exposed as a property so the view can bind to
/// <see cref="IsBusy"/> and <see cref="Error"/> directly.
/// </summary>
/// <example>
/// <code>
/// public BusyState Loading { get; } = new();
///
/// [RelayCommand]
/// private Task RefreshAsync() => Loading.RunAsync(LoadAsync);
/// </code>
/// </example>
public sealed class BusyState : BindableBase
{
    private bool _isBusy;
    private string? _error;
    private Exception? _exception;
    private int _depth;

    /// <summary>
    /// True while at least one operation runs.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Message of the last failure, cleared when the next operation starts.
    /// </summary>
    public string? Error
    {
        get => _error;
        private set => SetProperty(ref _error, value);
    }

    /// <summary>
    /// Last failure itself, for logging or for a view that wants the exception.
    /// </summary>
    public Exception? Exception
    {
        get => _exception;
        private set => SetProperty(ref _exception, value);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> and turns its state into <see cref="IsBusy"/> and
    /// <see cref="Error"/>; cancellation is not an error and is reported as <c>false</c>.
    /// </summary>
    /// <returns><c>true</c> when the operation completed without an exception.</returns>
    public Task<bool> RunAsync(Func<Task> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        return RunAsync(_ => operation(), CancellationToken.None);
    }

    /// <summary>
    /// Runs <paramref name="operation"/> with a token and reflects its state.
    /// </summary>
    /// <returns><c>true</c> when the operation completed without an exception.</returns>
    public async Task<bool> RunAsync(Func<CancellationToken, Task> operation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(operation);

        ClearError();

        if (Interlocked.Increment(ref _depth) == 1)
        {
            IsBusy = true;
        }

        try
        {
            await operation(cancellationToken).ConfigureAwait(true);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception)
        {
            Exception = exception;
            Error = exception.Message;
            return false;
        }
        finally
        {
            if (Interlocked.Decrement(ref _depth) == 0)
            {
                IsBusy = false;
            }
        }
    }

    /// <summary>
    /// Clears <see cref="Error"/> and <see cref="Exception"/>.
    /// </summary>
    public void ClearError()
    {
        Error = null;
        Exception = null;
    }
}
