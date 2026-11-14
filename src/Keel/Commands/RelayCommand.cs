using System.ComponentModel;

namespace Keel.Commands;

/// <summary>
/// Synchronous command over a delegate. <see cref="CanExecuteChanged"/> is raised only when
/// <see cref="NotifyCanExecuteChanged"/> is called, never on a timer.
/// </summary>
public sealed class RelayCommand : IRelayCommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    /// <summary>
    /// Creates a command that always can run.
    /// </summary>
    public RelayCommand(Action execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Creates a command with a <c>CanExecute</c> predicate.
    /// </summary>
    public RelayCommand(Action execute, Func<bool>? canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        _execute = execute;
        _canExecute = canExecute;
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => _canExecute is null || _canExecute();

    /// <inheritdoc />
    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute();
        }
    }

    /// <inheritdoc />
    public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Alias of <see cref="NotifyCanExecuteChanged"/>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();
}
