using System.ComponentModel;


namespace Keel.Commands;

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
    /// Creates a command over a delegate that takes the parameter and returns a <c>ValueTask</c>.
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
    public bool AllowConcurrent { get; init; }

    /// <summary>
    /// When true, a failed execution leaves the task faulted instead of only raising
    /// <c>ExecutionFailed</c>.
    /// </summary>
    public bool RethrowOnTask { get; init; }

    /// <inheritdoc />
    public Task? ExecutionTask => _executionTask;

    /// <inheritdoc />
    public bool IsRunning => _isRunning;

    /// <summary>
    /// Alias of <c>IsRunning</c>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool IsExecuting => IsRunning;

    /// <inheritdoc />
    public bool CanBeCanceled => IsRunning && _cancellation is { IsCancellationRequested: false };

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => CanExecute(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public bool CanExecute(T? parameter) => (AllowConcurrent || !IsRunning) && (_canExecute is null || _canExecute(parameter));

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

        Task task;

        try
        {
            task = _execute(parameter, cancellation.Token);
            task = task.IsCompleted ? Finish(task, cancellation, null) : RunAsync(task, cancellation);
        }
        catch (Exception exception)
        {
            task = Finish(null, cancellation, exception);
        }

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
    /// Alias of <c>NotifyCanExecuteChanged</c>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();

    private async Task RunAsync(Task execution, CancellationTokenSource cancellation)
    {
        try
        {
            await execution.ConfigureAwait(true);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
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
            if (Reset(cancellation))
            {
                NotifyCanExecuteChanged();
            }
        }
    }

    private Task Finish(Task? execution, CancellationTokenSource cancellation, Exception? failure)
    {
        failure ??= execution switch
        {
            { IsFaulted: true } => execution.Exception?.InnerException ?? execution.Exception!,
            { IsCanceled: true } when !cancellation.IsCancellationRequested => new TaskCanceledException(execution),
            _ => null,
        };

        if (failure is not null)
        {
            Report(failure);
        }

        Reset(cancellation);

        return RethrowOnTask && failure is not null
          ? execution ?? Task.FromException(failure)
          : Task.CompletedTask;
    }

    private bool Reset(CancellationTokenSource cancellation)
    {
        var owner = ReferenceEquals(_cancellation, cancellation);

        if (owner)
        {
            _isRunning = false;
            _cancellation = null;
        }

        cancellation.Dispose();

        return owner;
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
