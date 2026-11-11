namespace Keel.Commands;

/// <summary>
/// Asynchronous command. <see cref="Execute"/> starts the task and returns immediately, the command is
/// disabled while it runs (unless <see cref="AllowConcurrentExecutions"/> is on) and
/// <see cref="IAsyncRelayCommand.Cancel"/> stops the running execution.
/// </summary>
/// <remarks>
/// <see cref="System.Windows.Input.ICommand.Execute"/> returns <c>void</c>, so a faulted task cannot reach
/// the caller: failures are reported through <see cref="ExecutionFailed"/>. Cancellation is not a failure
/// and is reported nowhere.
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
    public bool AllowConcurrentExecutions { get; init; }

    /// <summary>
    /// When true, a failed execution leaves the task faulted instead of only raising
    /// <see cref="ExecutionFailed"/>; <c>false</c> keeps the application alive and reports the error.
    /// </summary>
    public bool FlowExceptionsToTaskScheduler { get; init; }

    /// <inheritdoc />
    public Task? ExecutionTask => _executionTask;

    /// <inheritdoc />
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Alias of <see cref="IsRunning"/>.
    /// </summary>
    public bool IsExecuting => IsRunning;

    /// <inheritdoc />
    public bool CanBeCanceled => IsRunning && _cancellation is { IsCancellationRequested: false };

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => (AllowConcurrentExecutions || !IsRunning) && (_canExecute == null || _canExecute());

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
    /// Alias of <see cref="NotifyCanExecuteChanged"/>.
    /// </summary>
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
            ExecutionFailed?.Invoke(exception);

            if (FlowExceptionsToTaskScheduler)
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
}

/// <summary>
/// Asynchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public sealed class AsyncRelayCommand<T> : IAsyncRelayCommand<T>
{
    private readonly Func<T?, CancellationToken, Task> _execute;
    private readonly Predicate<T?>? _canExecute;
    private CancellationTokenSource? _cancellation;
    private Task? _executionTask;
    private bool _isRunning;

    /// <summary>
    /// Creates a command over a delegate that takes the parameter.
    /// </summary>
    public AsyncRelayCommand(Func<T?, Task> execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Creates a command over a delegate that takes the parameter and a <c>CanExecute</c> predicate.
    /// </summary>
    public AsyncRelayCommand(Func<T?, Task> execute, Predicate<T?>? canExecute)
        : this((parameter, _) => execute(parameter), canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);
    }

    /// <summary>
    /// Creates a cancelable command over a delegate that takes the parameter and its token.
    /// </summary>
    public AsyncRelayCommand(Func<T?, CancellationToken, Task> execute, Predicate<T?>? canExecute = null)
    {
        ArgumentNullException.ThrowIfNull(execute);

        _execute = execute;
        _canExecute = canExecute;
    }

    /// <summary>
    /// Creates a command over a delegate that takes the parameter and returns a <see cref="ValueTask"/>.
    /// </summary>
    public AsyncRelayCommand(Func<T?, ValueTask> execute, Predicate<T?>? canExecute = null)
        : this((parameter, _) => execute(parameter).AsTask(), canExecute)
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
    public bool AllowConcurrentExecutions { get; init; }

    /// <summary>
    /// When true, a failed execution leaves the task faulted instead of only raising
    /// <see cref="ExecutionFailed"/>.
    /// </summary>
    public bool FlowExceptionsToTaskScheduler { get; init; }

    /// <inheritdoc />
    public Task? ExecutionTask => _executionTask;

    /// <inheritdoc />
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Alias of <see cref="IsRunning"/>.
    /// </summary>
    public bool IsExecuting => IsRunning;

    /// <inheritdoc />
    public bool CanBeCanceled => IsRunning && _cancellation is { IsCancellationRequested: false };

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => CanExecute(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public bool CanExecute(T? parameter) => (AllowConcurrentExecutions || !IsRunning) && (_canExecute == null || _canExecute(parameter));

    /// <inheritdoc />
    public void Execute(object? parameter) => _ = ExecuteAsync(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public void Execute(T? parameter) => _ = ExecuteAsync(parameter);

    /// <inheritdoc />
    public Task ExecuteAsync(object? parameter) => ExecuteAsync(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public Task ExecuteAsync(T? parameter)
    {
        if (!CanExecute(parameter))
        {
            return Task.CompletedTask;
        }

        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        _isRunning = true;
        var task = RunAsync(parameter, cancellation);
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
    /// Alias of <see cref="NotifyCanExecuteChanged"/>.
    /// </summary>
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();

    private async Task RunAsync(T? parameter, CancellationTokenSource cancellation)
    {
        try
        {
            await _execute(parameter, cancellation.Token).ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ExecutionFailed?.Invoke(exception);

            if (FlowExceptionsToTaskScheduler)
            {
                throw;
            }
        }
        finally
        {
            if (ReferenceEquals(_cancellation, cancellation))
            {
                _isRunning = false;
                _cancellation = null;
                NotifyCanExecuteChanged();
            }

            cancellation.Dispose();
        }
    }
}
