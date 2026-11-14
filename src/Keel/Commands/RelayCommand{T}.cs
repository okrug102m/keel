using System.ComponentModel;

namespace Keel.Commands;

/// <summary>
/// Synchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public sealed class RelayCommand<T> : IRelayCommand<T>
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
    public bool CanExecute(T? parameter) => _canExecute is null || _canExecute(parameter);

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
    /// Alias of <see cref="NotifyCanExecuteChanged"/>; kept for callers that use the older name.
    /// </summary>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public void RaiseCanExecuteChanged() => NotifyCanExecuteChanged();
}
