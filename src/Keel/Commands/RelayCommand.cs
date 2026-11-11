using System.Windows.Input;

namespace Keel.Commands;

/// <summary>
/// Synchronous <see cref="ICommand"/> over a delegate. <see cref="CanExecuteChanged"/> is raised
/// only when <see cref="RaiseCanExecuteChanged"/> is called, never on a timer.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action execute;
    private readonly Func<bool>? canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute == null || canExecute();

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            execute();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}

/// <summary>Synchronous <see cref="ICommand"/> with a typed parameter.</summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?> execute;
    private readonly Predicate<T?>? canExecute;

    public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute = null)
    {
        this.execute = execute ?? throw new ArgumentNullException(nameof(execute));
        this.canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => canExecute == null || canExecute(Cast(parameter));

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
        {
            execute(Cast(parameter));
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
