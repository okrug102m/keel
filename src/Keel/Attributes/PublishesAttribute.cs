
namespace Keel.Attributes;

/// <summary>
/// Publishes a message after a <c>[Command]</c> method finishes successfully: the generator wraps the
/// command, so the message is sent only when the body did not throw. This is the short form of
/// <c>messenger.Publish(new Saved())</c> at the end of a command.
/// </summary>
/// <remarks>
/// <para>
/// The message type must have a public parameterless constructor, and the containing type must derive from
/// <c>ManagedObject</c>: the generated command takes the screen channel from the scope the object was
/// created from.
/// </para>
/// <para>
/// A message that carries data needs its values, so such a command publishes it in its own body; this
/// attribute is for a notification without a payload.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// [Command]
/// [Publishes(typeof(OrderSaved))]
/// private Task SaveAsync(CancellationToken cancellationToken) =&gt; repository.SaveAsync(cancellationToken);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class PublishesAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute for one message type.
    /// </summary>
    /// <param name="messageType">Type of the message published after a successful run.</param>
    public PublishesAttribute(Type messageType)
    {
        ArgumentNullException.ThrowIfNull(messageType);

        MessageType = messageType;
    }

    /// <summary>
    /// Type of the message published after a successful run.
    /// </summary>
    public Type MessageType { get; }
}
