

namespace Keel.Models.Common;

/// <summary>
/// Busy and error state of one operation, usually exposed as a property so the view can bind to
/// <see cref="IsBusy"/> and <see cref="Error"/> directly.
/// </summary>
/// <example>
/// <code>
/// public BusyState Loading { get; } = new();
///
/// [Command]
/// private Task RefreshAsync() => Loading.RunAsync(LoadAsync);
/// </code>
/// </example>
public class BusyState : BindableBase
{
    private readonly Func<Exception, string>? _errorText;
    private readonly Action<Exception>? _onError;
    private bool _isBusy;
    private string? _error;
    private Exception? _exception;
    private int _depth;

    /// <summary>
    /// Creates the state.
    /// </summary>
    /// <param name="errorText">
    /// Turns a failure into the text of <see cref="Error"/> and wins over <see cref="Keel.Runtime.KeelRuntime.ErrorText"/>;
    /// <c>null</c> keeps the global formatter.
    /// </param>
    /// <param name="onError">
    /// Receives every failure before it becomes <see cref="Error"/>, which is where logging belongs; it is not
    /// a formatter and does not change the text. A cancellation is not a failure and is not reported.
    /// </param>
    public BusyState(Func<Exception, string>? errorText = null, Action<Exception>? onError = null)
    {
        _errorText = errorText;
        _onError = onError;
    }

    /// <summary>
    /// True while at least one operation runs.
    /// </summary>
    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    /// <summary>
    /// Message of the last failure, cleared when the next operation starts: the result of
    /// <see cref="Keel.Runtime.KeelRuntime.ErrorText"/>, the formatter passed to the constructor, or
    /// <see cref="Exception.Message"/> when neither is set.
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
            OnSucceeded();
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return false;
        }
        catch (Exception exception)
        {
            Report(exception);
            Exception = exception;
            Error = Text(exception);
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
    /// Called right after a successful run and before <see cref="IsBusy"/> goes down, so a derived state
    /// publishes its result while the busy flag still describes the run that produced it.
    /// </summary>
    protected virtual void OnSucceeded()
    {
    }

    /// <summary>
    /// Clears <see cref="Error"/> and <see cref="Exception"/>.
    /// </summary>
    public void ClearError()
    {
        Error = null;
        Exception = null;
    }

    private string Text(Exception exception)
    {
        var format = _errorText ?? KeelRuntime.ErrorText;

        if (format is null)
        {
            return exception.Message;
        }

        try
        {
            return format(exception);
        }
        catch (Exception)
        {
            // The formatter failed: the technical text is better than a lost error state.
            return exception.Message;
        }
    }

    private void Report(Exception exception)
    {
        if (_onError is null)
        {
            return;
        }

        try
        {
            _onError(exception);
        }
        catch (Exception)
        {
            // The handler failed: the original error matters more than a failure in the handler, so keep it.
        }
    }
}
