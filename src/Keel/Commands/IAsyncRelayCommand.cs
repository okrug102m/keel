namespace Keel.Commands;

/// <summary>
/// Asynchronous command: exposes the running task, cancels it and reports failures, because
/// <see cref="System.Windows.Input.ICommand.Execute"/> cannot return anything.
/// </summary>
public interface IAsyncRelayCommand : IRelayCommand
{
    /// <summary>
    /// The last execution, or <c>null</c> when the command never ran.
    /// </summary>
    Task? ExecutionTask { get; }

    /// <summary>
    /// True while <see cref="ExecutionTask"/> is not completed.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// True when the running execution can still be cancelled.
    /// </summary>
    bool CanBeCanceled { get; }

    /// <summary>
    /// When true, a call made while the command runs starts another execution instead of being ignored.
    /// </summary>
    bool AllowConcurrentExecutions { get; }

    /// <summary>
    /// Starts the execution and returns the task that represents it, so an <c>async</c> caller can await it
    /// instead of subscribing to <see cref="ExecutionFailed"/>. Does nothing and returns a completed task when
    /// <c>CanExecute</c> is false.
    /// </summary>
    Task ExecuteAsync(object? parameter);

    /// <summary>
    /// Cancels the running execution; does nothing when the command is idle or already cancelled.
    /// </summary>
    void Cancel();

    /// <summary>
    /// Raised for every execution that failed with an exception other than cancellation.
    /// </summary>
    event Action<Exception>? ExecutionFailed;
}

/// <summary>
/// Asynchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public interface IAsyncRelayCommand<in T> : IAsyncRelayCommand, IRelayCommand<T>
{
    /// <summary>
    /// Starts the execution with <paramref name="parameter"/> and returns the task that represents it.
    /// </summary>
    Task ExecuteAsync(T? parameter);
}
