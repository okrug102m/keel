using System.Windows.Input;

namespace Keel.Commands;

/// <summary>
/// <see cref="ICommand"/> with an explicit way to re-evaluate <see cref="ICommand.CanExecute"/>.
/// The framework never polls the state: the owner of the command calls the method.
/// </summary>
public interface IRelayCommand : ICommand
{
    /// <summary>
    /// Raises <see cref="ICommand.CanExecuteChanged"/>.
    /// </summary>
    void NotifyCanExecuteChanged();
}

/// <summary>
/// Synchronous command with a typed parameter.
/// </summary>
/// <typeparam name="T">Type of the parameter; <c>null</c> is passed as <c>default</c>.</typeparam>
public interface IRelayCommand<in T> : IRelayCommand
{
    /// <summary>
    /// True when the command can run with <paramref name="parameter"/>.
    /// </summary>
    bool CanExecute(T? parameter);

    /// <summary>
    /// Runs the command with <paramref name="parameter"/>.
    /// </summary>
    void Execute(T? parameter);
}
