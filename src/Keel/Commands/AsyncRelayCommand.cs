using System.ComponentModel;

namespace Keel.Commands;

/// <summary>
/// Asynchronous command. <see cref="Execute"/> starts the task and returns immediately, the command is
/// disabled while it runs (unless <see cref="AllowConcurrent"/> is on) and
/// <see cref="IAsyncRelayCommand.Cancel"/> stops the running execution.
/// </summary>
/// <remarks>
/// <see cref="System.Windows.Input.ICommand.Execute"/> returns <c>void</c>, so a faulted task cannot reach
/// the caller: failures are reported through <see cref="ExecutionFailed"/> and, when nobody listens, through
/// <see cref="KeelRuntime.UnhandledError"/>. Cancellation is not a failure and is reported nowhere.
/// </remarks>
public sealed class AsyncRelayCommand : IAsyncRelayCommand
{
    private readonly Func<CancellationToken, Task> _execute;
    private readonly Func<bool>? _canExecute;
    private CancellationTokenSource? _cancellation;
    private Task? _executionTask;
    private bool _isRunning;

    /// <summary>
    /// Creates a command over a task-returning delegate.
    /// </summary>
    public AsyncRelayCommand(Func<Task> execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Creates a command over a task-returning delegate with a <c>CanExecute</c> predicate.
    /// </summary>
    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute)
        : this(_ => execute(), canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <summary>
    /// Creates a command that observes cancellation through its token.
    /// </summary>
    public AsyncRelayCommand(Func<CancellationToken, Task> execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Creates a cancelable command with a <c>CanExecute</c> predicate.
    /// </summary>
    public AsyncRelayCommand(Func<CancellationToken, Task> execute, Func<bool>? canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        _execute = execute;
        _canExecute = canExecute;
    }

    /// <summary>
    /// Creates a command over a <see cref="ValueTask"/> delegate.
    /// </summary>
    public AsyncRelayCommand(Func<ValueTask> execute, Func<bool>? canExecute = null)
        : this(_ => execute().AsTask(), canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <summary>
    /// Creates a cancelable command over a <see cref="ValueTask"/> delegate.
    /// </summary>
    public AsyncRelayCommand(Func<CancellationToken, ValueTask> execute, Func<bool>? canExecute = null)
        : this(token => execute(token).AsTask(), canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public event Action<Exception>? ExecutionFailed;

    /// <summary>
    /// When true, a call made while the command runs starts another execution instead of being ignored.
    /// </summary>
    public bool AllowConcurrent { get; init; }

    /// <summary>
    /// When true, a failed execution leaves the task faulted instead of only raising
    /// <see cref="ExecutionFailed"/>; <c>false</c> keeps the application alive and reports the error.
    /// </summary>
    public bool RethrowOnTask { get; init; }

    /// <inheritdoc />
    public Task? ExecutionTask => _executionTask;

    /// <inheritdoc />
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Alias of <see cref="IsRunning"/>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsExecuting => IsRunning;

    /// <inheritdoc />
    public bool CanBeCanceled => IsRunning && _cancellation is { IsCancellationRequested: false };

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => (AllowConcurrent || !IsRunning) && (_canExecute is null || _canExecute());

    /// <inheritdoc />
    public void Execute(object? parameter) => _ = ExecuteAsync(parameter);

    /// <inheritdoc />
    public Task ExecuteAsync(object? parameter)
    {
        if (!CanExecute(parameter))
        {
            return Task.CompletedTask;
        }

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _isRunning = true;
        var task = RunAsync(cancellation);
        _executionTask = task;
        NotifyCanExecuteChanged();

        return task;
    }

    /// <inheritdoc />
    public void Cancel()
    {
        if (CanBeCanceled)
        {
            _cancellation!.Cancel();
        }
    }

    /// <inheritdoc />
    public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Alias of <see cref="NotifyCanExecuteChanged"/>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();

    private async Task RunAsync(CancellationTokenSource cancellation)
    {
        try
        {
            await _execute(cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Cancellation is the expected end of a cancelled run, not a failure.
        }
        catch (Exception exception)
        {
            Report(exception);

            if (RethrowOnTask)
            {
                throw;
            }
        }
        finally
        {
            // A newer execution may have replaced this one: only the owner resets the state.
            if (ReferenceEquals(_cancellation, cancellation))
            {
                _isRunning = false;
                _cancellation = null;
                NotifyCanExecuteChanged();
            }

            cancellation.Dispose();
        }
    }

    /// <summary>
    /// Hands the error to the subscriber or, without one, to the single sink of the application: the command
    /// starts from <c>ICommand.Execute</c>, which returns nothing, so otherwise the error would vanish.
    /// </summary>
    private void Report(Exception exception)
    {
        try
        {
            if (ExecutionFailed is { } handler)
            {
                handler(exception);
                return;
            }

            KeelRuntime.UnhandledError?.Invoke(exception);
        }
        catch (Exception)
        {
            // A failure of the sink must not replace the original error of the command.
        }
    }
}
