using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace FragmentManager.Commands
{
  /// <summary>
  /// Asynchronous <see cref="ICommand"/>. The command disables itself while the task runs, so the UI
  /// cannot start a second execution, and it never blocks the calling thread: <see cref="Execute"/>
  /// starts the task and returns immediately.
  /// </summary>
  /// <remarks>
  /// <see cref="ICommand.Execute"/> returns <c>void</c>, so a faulted task cannot propagate to the
  /// caller. Failures are reported through <see cref="ExecutionFailed"/> instead of being swallowed.
  /// </remarks>
  public sealed class AsyncRelayCommand : ICommand
  {
    private readonly Func<Task> execute;
    private readonly Func<bool>? canExecute;
    private bool isExecuting;

    public AsyncRelayCommand(Func<Task> execute, Func<bool>? canExecute = null)
    {
      this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
      this.canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public event Action<Exception>? ExecutionFailed;

    public bool IsExecuting => isExecuting;

    public bool CanExecute(object? parameter) => !isExecuting && (canExecute == null || canExecute());

    public async void Execute(object? parameter)
    {
      if (!CanExecute(parameter))
        return;

      isExecuting = true;
      RaiseCanExecuteChanged();

      try
      {
        await execute();
      }
      catch (Exception exception)
      {
        ExecutionFailed?.Invoke(exception);
      }
      finally
      {
        isExecuting = false;
        RaiseCanExecuteChanged();
      }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
  }
}
