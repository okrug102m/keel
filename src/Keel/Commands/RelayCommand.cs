namespace Keel.Commands;

/// <summary>
/// Synchronous command over a delegate. <see cref="CanExecuteChanged"/> is raised only when
/// <see cref="NotifyCanExecuteChanged"/> is called, never on a timer.
/// </summary>
public class RelayCommand : IRelayCommand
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
    public bool CanExecute(object? parameter) => _canExecute == null || _canExecute();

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
    /// Alias of <see cref="NotifyCanExecuteChanged"/>.
    /// </summary>
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();
}

/// <summary>
/// Synchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public class RelayCommand<T> : IRelayCommand<T>
{
    private readonly Action<T?> _execute;
    private readonly Predicate<T?>? _canExecute;

    /// <summary>
    /// Creates a command that always can run.
    /// </summary>
    public RelayCommand(Action<T?> execute)
        : this(execute, null)
    {
    }

    /// <summary>
    /// Creates a command with a <c>CanExecute</c> predicate over the parameter.
    /// </summary>
    public RelayCommand(Action<T?> execute, Predicate<T?>? canExecute)
    {
        ArgumentNullException.ThrowIfNull(execute);

        _execute = execute;
        _canExecute = canExecute;
    }

    /// <inheritdoc />
    public event EventHandler? CanExecuteChanged;

    /// <inheritdoc />
    public bool CanExecute(object? parameter) => CanExecute(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public bool CanExecute(T? parameter) => _canExecute == null || _canExecute(parameter);

    /// <inheritdoc />
    public void Execute(object? parameter) => Execute(CommandParameter.Cast<T>(parameter));

    /// <inheritdoc />
    public void Execute(T? parameter)
    {
        if (CanExecute(parameter))
        {
            _execute(parameter);
        }
    }

    /// <inheritdoc />
    public void NotifyCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Alias of <see cref="NotifyCanExecuteChanged"/>.
    /// </summary>
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();
}
