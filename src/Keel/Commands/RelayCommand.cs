using System.Windows.Input;

namespace Keel.Commands;

/// <summary>
/// Synchronous <see cref="ICommand"/> over a delegate. <see cref="CanExecuteChanged"/> is raised
/// only when <see cref="RaiseCanExecuteChanged"/> is called, never on a timer.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>
/// Synchronous <see cref="ICommand"/> with a typed parameter.
/// </summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> _execute;
    private readonly Predicate<T?>? _canExecute;

    public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(Cast(parameter));

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute(Cast(parameter));
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    private static T? Cast(object? parameter)
    {
        if (parameter is T typed)
        {
            return typed;
        }

        if (parameter == null && default(T?) == null)
        {
            return default;
        }

        throw new ArgumentException($"Command parameter must be of type {typeof(T)}.", nameof(parameter));
    }
}
