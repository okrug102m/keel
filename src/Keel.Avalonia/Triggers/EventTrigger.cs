using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;
using Avalonia.Threading;

namespace Keel.Triggers;

/// <summary>
/// Applies a style for a moment when an event fires:
/// <c>keel:EventTrigger.Event="PointerEnter" keel:EventTrigger.Style="{StaticResource Glow}"</c>. The style is
/// removed after <see cref="DurationProperty"/> milliseconds, which is what a highlight needs; a persistent
/// state belongs to <see cref="DataTrigger"/>.
/// </summary>
public static class EventTrigger
{
    /// <summary>Name of the event.</summary>
    public static readonly AttachedProperty<string?> EventProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Event");

    /// <summary>Style applied while the event is fresh.</summary>
    public static readonly AttachedProperty<Style?> StyleProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Style?>("Style");

    /// <summary>How long the style stays, in milliseconds; 250 by default.</summary>
    public static readonly AttachedProperty<int> DurationProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, int>("Duration", 250);

    static EventTrigger()
    {
        EventProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        DurationProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the event name.</summary>
    public static string? GetEvent(AvaloniaObject target) => target.GetValue(EventProperty);

    /// <summary>Sets the event name.</summary>
    public static void SetEvent(AvaloniaObject target, string? value) => target.SetValue(EventProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(AvaloniaObject target) => target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(AvaloniaObject target, Style? value) => target.SetValue(StyleProperty, value);

    /// <summary>Reads the duration.</summary>
    public static int GetDuration(AvaloniaObject target) => target.GetValue(DurationProperty);

    /// <summary>Sets the duration.</summary>
    public static void SetDuration(AvaloniaObject target, int value) => target.SetValue(DurationProperty, value);

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The event is named in XAML by the application; the control type is rooted by its view.")]
    private static void Rewire(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, typeof(EventTrigger), () =>
        {
            if (GetEvent(control) is not { Length: > 0 } name || GetStyle(control) is not { } style)
            {
                return null;
            }

            var eventInfo = control.GetType().GetEvent(name, BindingFlags.Instance | BindingFlags.Public);
            var handlerType = eventInfo?.EventHandlerType;
            var parameters = handlerType?.GetMethod("Invoke")?.GetParameters();

            if (eventInfo is null || handlerType is null || parameters is not { Length: 2 })
            {
                return null;
            }

            var forwarderType = typeof(StyleForwarder<>).MakeGenericType(parameters[1].ParameterType);
            var forwarder = Activator.CreateInstance(forwarderType, control, style);
            var handler = forwarder is null
              ? null
              : Delegate.CreateDelegate(
                handlerType,
                forwarder,
                nameof(StyleForwarder<object>.Forward),
                ignoreCase: false,
                throwOnBindFailure: false);

            if (handler is null)
            {
                return null;
            }

            eventInfo.AddEventHandler(control, handler);

            return new Behaviors.ActionSubscription(() =>
            {
                eventInfo.RemoveEventHandler(control, handler);
                (forwarder as StyleForwarderBase)?.Stop();
                TriggerSupport.Apply(control, style, active: false);
            });
        });
    }
}

/// <summary>
/// Non-generic handle used to stop a style forwarder when the trigger is detached.
/// </summary>
file abstract class StyleForwarderBase
{
    public abstract void Stop();
}

/// <summary>
/// Applies the style on every event and takes it away after the duration, restarting the timer each time.
/// </summary>
file sealed class StyleForwarder<TArgs> : StyleForwarderBase
{
    private readonly Control _control;
    private readonly Style _style;
    private DispatcherTimer? _timer;

    public StyleForwarder(Control control, Style style)
    {
        _control = control;
        _style = style;
    }

    public void Forward(object? sender, TArgs args)
    {
        _ = sender;
        _ = args;

        TriggerSupport.Apply(_control, _style, active: true);

        _timer?.Stop();
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(EventTrigger.GetDuration(_control), 1)) };
        _timer.Tick += (_, _) =>
        {
            _timer?.Stop();
            TriggerSupport.Apply(_control, _style, active: false);
        };
        _timer.Start();
    }

    public override void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }
}
