using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Subscribes a forwarder to an event named in XAML. The event is only known at runtime, so the subscription
/// looks it up by name; the forwarder is an ordinary instance the caller created, so nothing is generated or
/// constructed at runtime and the subscription works in a trimmed and AOT-compiled application.
/// </summary>
internal static class EventHook
{
    private const string ReflectionReason =
      "The event is named in XAML, so its handler type is only known at runtime.";

    private static readonly MethodInfo ForwardMethod =
      typeof(IEventForwarder).GetMethod(nameof(IEventForwarder.Forward))
      ?? throw new InvalidOperationException("The forwarder method was not found.");

    /// <summary>
    /// Subscribes <paramref name="forwarder"/> to the event <paramref name="name"/> of <paramref name="control"/>.
    /// </summary>
    /// <param name="control">Control that raises the event.</param>
    /// <param name="name">Name of the event as it is written in XAML.</param>
    /// <param name="forwarder">Object that receives the event.</param>
    /// <returns>Subscription that removes the handler.</returns>
    [RequiresUnreferencedCode(ReflectionReason)]
    public static IDisposable Subscribe(Control control, string name, IEventForwarder forwarder)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(forwarder);

        var controlType = control.GetType();
        var eventInfo = controlType.GetEvent(name, BindingFlags.Instance | BindingFlags.Public)
          ?? throw new InvalidOperationException($"'{controlType}' has no public event '{name}'.");

        var handlerType = eventInfo.EventHandlerType
          ?? throw new InvalidOperationException($"The event '{name}' of '{controlType}' has no handler type.");

        var parameters = handlerType.GetMethod(nameof(Action.Invoke))?.GetParameters();

        if (parameters is not { Length: 2 } || !typeof(EventArgs).IsAssignableFrom(parameters[1].ParameterType))
        {
            throw new InvalidOperationException(
              $"The event '{name}' of '{controlType}' does not follow the (sender, EventArgs) shape and cannot be forwarded.");
        }

        var handler = Delegate.CreateDelegate(handlerType, forwarder, ForwardMethod, throwOnBindFailure: false)
          ?? throw new InvalidOperationException(
            $"The handler of '{name}' on '{controlType}' cannot be bound to the forwarder.");

        eventInfo.AddEventHandler(control, handler);

        return new ActionSubscription(() => eventInfo.RemoveEventHandler(control, handler));
    }
}
