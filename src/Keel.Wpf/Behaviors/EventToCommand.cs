using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;
using System.Windows.Input;

namespace Keel.Behaviors;

/// <summary>
/// Subscribes to any CLR or routed event by name and runs the command:
/// <c>&lt;Button keel:EventToCommand.Event="Click" keel:EventToCommand.Command="{Binding Select}" /&gt;</c>.
/// </summary>
public static class EventToCommand
{
    /// <summary>Name of the event.</summary>
    public static readonly DependencyProperty EventProperty =
      DependencyProperty.RegisterAttached("Event", typeof(string), typeof(EventToCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Command executed when the event fires.</summary>
    public static readonly DependencyProperty CommandProperty =
      DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(EventToCommand), new PropertyMetadata(null, OnChanged));

    /// <summary>Parameter passed to the command; the event arguments when not set.</summary>
    public static readonly DependencyProperty CommandParameterProperty =
      DependencyProperty.RegisterAttached("CommandParameter", typeof(object), typeof(EventToCommand), new PropertyMetadata(null));

    /// <summary>Reads the event name.</summary>
    public static string? GetEvent(DependencyObject target) => (string?)target.GetValue(EventProperty);

    /// <summary>Sets the event name.</summary>
    public static void SetEvent(DependencyObject target, string? value) => target.SetValue(EventProperty, value);

    /// <summary>Reads the command.</summary>
    public static ICommand? GetCommand(DependencyObject target) => (ICommand?)target.GetValue(CommandProperty);

    /// <summary>Sets the command.</summary>
    public static void SetCommand(DependencyObject target, ICommand? value) => target.SetValue(CommandProperty, value);

    /// <summary>Reads the parameter.</summary>
    public static object? GetCommandParameter(DependencyObject target) => target.GetValue(CommandParameterProperty);

    /// <summary>Sets the parameter.</summary>
    public static void SetCommandParameter(DependencyObject target, object? value) => target.SetValue(CommandParameterProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not FrameworkElement element)
        {
            return;
        }

        Rewire(element);
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The event is named in XAML by the application; the element type is rooted by its view.")]
    private static void Rewire(FrameworkElement element)
    {
        BehaviorSupport.Replace(element, typeof(EventToCommand), () =>
        {
            if (GetEvent(element) is not { Length: > 0 } name || GetCommand(element) is null)
            {
                return null;
            }

            var eventInfo = element.GetType().GetEvent(name, BindingFlags.Instance | BindingFlags.Public);
            var handlerType = eventInfo?.EventHandlerType;
            var parameters = handlerType?.GetMethod("Invoke")?.GetParameters();

            if (eventInfo is null || handlerType is null || parameters is not { Length: 2 })
            {
                return null;
            }

            var forwarderType = typeof(EventForwarder<>).MakeGenericType(parameters[1].ParameterType);
            var forwarder = Activator.CreateInstance(forwarderType, element);
            var handler = forwarder is null
              ? null
              : Delegate.CreateDelegate(handlerType, forwarder, nameof(EventForwarder<object>.Forward), ignoreCase: false, throwOnBindFailure: false);

            if (handler is null)
            {
                return null;
            }

            eventInfo.AddEventHandler(element, handler);
            return new ActionSubscription(() => eventInfo.RemoveEventHandler(element, handler));
        });
    }
}

/// <summary>
/// Adapter that turns an event with any <typeparamref name="TArgs"/> into a command execution with the
/// event arguments as parameter.
/// </summary>
internal sealed class EventForwarder<TArgs>
{
    private readonly FrameworkElement _element;

    public EventForwarder(FrameworkElement element) => _element = element;

    public void Forward(object? sender, TArgs args)
    {
        _ = sender;

        var parameter = EventToCommand.GetCommandParameter(_element) ?? args;

        _ = BehaviorSupport.TryExecute(EventToCommand.GetCommand(_element), parameter);
    }
}
