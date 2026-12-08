using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Turns an event whose arguments derive from <see cref="EventArgs"/> into a command execution with the
/// event arguments as parameter.
/// </summary>
internal sealed class EventForwarder : IEventForwarder
{
    private readonly Control _control;

    public EventForwarder(Control control) => _control = control;

    public void Forward(object? sender, EventArgs args)
    {
        _ = sender;

        var command = EventToCommand.GetCommand(_control);
        var parameter = EventToCommand.GetCommandParameter(_control) ?? args;

        if (command?.CanExecute(parameter) == true)
        {
            command.Execute(parameter);
        }
    }
}
