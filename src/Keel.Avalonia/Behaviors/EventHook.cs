using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using Avalonia.Controls;

namespace Keel.Behaviors;

/// <summary>
/// Subscribes a forwarder to an event named in XAML. The event and the type of its arguments are only known at
/// runtime, so the subscription needs reflection and dynamic code; both requirements are declared here, and a
/// build without dynamic code gets an explicit error instead of an obscure failure inside Avalonia.
/// </summary>
internal static class EventHook
{
    private const string ReflectionReason =
      "The event is named in XAML, so the handler type and the forwarder it needs are only known at runtime.";

    private const string DynamicCodeReason =
      "The forwarder is closed over the event argument type at runtime, which NativeAOT cannot compile.";

    /// <summary>
    /// Subscribes a forwarder of <paramref name="forwarderDefinition"/> to the event <paramref name="name"/>.
    /// </summary>
    /// <param name="control">Control that raises the event.</param>
    /// <param name="name">Name of the event as it is written in XAML.</param>
    /// <param name="forwarderDefinition">Open generic type with a <c>Forward</c> method; closed over the arguments.</param>
    /// <param name="arguments">Constructor arguments after the control itself.</param>
    /// <param name="forwarder">Instance that was subscribed, so the caller can stop it on detach.</param>
    /// <returns>Subscription that removes the handler.</returns>
    [RequiresUnreferencedCode(ReflectionReason)]
    [RequiresDynamicCode(DynamicCodeReason)]
    public static IDisposable Subscribe(
      Control control,
      string name,
      Type forwarderDefinition,
      object?[] arguments,
      out object? forwarder)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentNullException.ThrowIfNull(forwarderDefinition);
        ArgumentNullException.ThrowIfNull(arguments);

        if (!RuntimeFeature.IsDynamicCodeSupported)
        {
            throw new NotSupportedException(
              $"The event '{name}' is wired through reflection, which this trimmed or NativeAOT build does not " +
              "support. Bind the command in the view instead of naming the event in XAML.");
        }

        var controlType = control.GetType();
        var eventInfo = controlType.GetEvent(name, BindingFlags.Instance | BindingFlags.Public)
          ?? throw new InvalidOperationException($"'{controlType}' has no public event '{name}'.");

        var handlerType = eventInfo.EventHandlerType
          ?? throw new InvalidOperationException($"The event '{name}' of '{controlType}' has no handler type.");

        var parameters = handlerType.GetMethod("Invoke")?.GetParameters();

        if (parameters is not { Length: 2 })
        {
            throw new InvalidOperationException(
              $"The event '{name}' of '{controlType}' does not follow the (sender, args) shape and cannot be forwarded.");
        }

        var forwarderType = forwarderDefinition.MakeGenericType(parameters[1].ParameterType);
        var created = Activator.CreateInstance(forwarderType, [control, .. arguments])
          ?? throw new InvalidOperationException($"The forwarder for '{name}' could not be created.");

        var handler = Delegate.CreateDelegate(handlerType, created, "Forward", ignoreCase: false, throwOnBindFailure: false)
          ?? throw new InvalidOperationException(
            $"The forwarder does not match the handler type of '{name}' on '{controlType}'.");

        eventInfo.AddEventHandler(control, handler);
        forwarder = created;

        return new ActionSubscription(() => eventInfo.RemoveEventHandler(control, handler));
    }
}
