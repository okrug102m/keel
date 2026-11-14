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
