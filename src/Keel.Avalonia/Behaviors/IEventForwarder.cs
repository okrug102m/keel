namespace Keel.Behaviors;

/// <summary>
/// Receives an event whose arguments derive from <see cref="EventArgs"/> and hands it to the behavior that
/// asked for it. A forwarder is an ordinary object: the behavior creates it, the hook only binds it to the
/// event, so no type and no constructor is built at runtime.
/// </summary>
internal interface IEventForwarder
{
    /// <summary>Called for every event the hook is subscribed to.</summary>
    /// <param name="sender">Object that raised the event.</param>
    /// <param name="args">Event arguments.</param>
    void Forward(object? sender, EventArgs args);
}
