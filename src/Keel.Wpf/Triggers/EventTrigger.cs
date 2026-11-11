using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace Keel.Triggers;

/// <summary>
/// Applies a style for a moment when an event fires:
/// <c>keel:EventTrigger.Event="MouseEnter" keel:EventTrigger.Style="{StaticResource Glow}"</c>. The style is
/// removed after <see cref="DurationProperty"/> milliseconds; a persistent state belongs to
/// <see cref="DataTrigger"/>.
/// </summary>
public static class EventTrigger
{
    /// <summary>Name of the event.</summary>
    public static readonly DependencyProperty EventProperty =
      DependencyProperty.RegisterAttached("Event", typeof(string), typeof(EventTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>Style applied while the event is fresh.</summary>
    public static readonly DependencyProperty StyleProperty =
      DependencyProperty.RegisterAttached("Style", typeof(Style), typeof(EventTrigger), new PropertyMetadata(null, OnChanged));

    /// <summary>How long the style stays, in milliseconds; 250 by default.</summary>
    public static readonly DependencyProperty DurationProperty =
      DependencyProperty.RegisterAttached("Duration", typeof(int), typeof(EventTrigger), new PropertyMetadata(250, OnChanged));

    /// <summary>Reads the event name.</summary>
    public static string? GetEvent(DependencyObject target) => (string?)target.GetValue(EventProperty);

    /// <summary>Sets the event name.</summary>
    public static void SetEvent(DependencyObject target, string? value) => target.SetValue(EventProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(DependencyObject target) => (Style?)target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(DependencyObject target, Style? value) => target.SetValue(StyleProperty, value);

    /// <summary>Reads the duration.</summary>
    public static int GetDuration(DependencyObject target) => (int)target.GetValue(DurationProperty);

    /// <summary>Sets the duration.</summary>
    public static void SetDuration(DependencyObject target, int value) => target.SetValue(DurationProperty, value);

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2075",
      Justification = "The event is named in XAML by the application; the element type is rooted by its view.")]
    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        _ = args;

        if (target is not FrameworkElement element)
        {
            return;
        }

        Keel.Behaviors.BehaviorSupport.Replace(element, typeof(EventTrigger), () =>
        {
            if (GetStyle(element) is not { } style || GetEvent(element) is not { Length: > 0 } eventName)
            {
                return null;
            }

            var eventInfo = element.GetType().GetEvent(eventName, BindingFlags.Instance | BindingFlags.Public);
            var handlerType = eventInfo?.EventHandlerType;
            var parameters = handlerType?.GetMethod("Invoke")?.GetParameters();

            if (eventInfo is null || handlerType is null || parameters is not { Length: 2 })
            {
                return null;
            }

            var forwarderType = typeof(StyleForwarder<>).MakeGenericType(parameters[1].ParameterType);
            var forwarder = Activator.CreateInstance(forwarderType, element, style);
            var handler = forwarder is null
              ? null
              : Delegate.CreateDelegate(handlerType, forwarder, nameof(StyleForwarder<object>.Forward), ignoreCase: false, throwOnBindFailure: false);

            if (handler is null)
            {
                return null;
            }

            eventInfo.AddEventHandler(element, handler);

            return new Keel.Behaviors.ActionSubscription(() =>
            {
                eventInfo.RemoveEventHandler(element, handler);
                (forwarder as StyleForwarderBase)?.Stop();
                TriggerSupport.Apply(element, style, active: false);
            });
        });
    }
}

/// <summary>
/// Applies the style on every event and takes it away after the duration, restarting the timer each time.
/// </summary>
internal abstract class StyleForwarderBase
{
    public abstract void Stop();
}

/// <summary>
/// Applies the style on every event and takes it away after the duration, restarting the timer each time.
/// </summary>
internal sealed class StyleForwarder<TArgs> : StyleForwarderBase
{
    private readonly FrameworkElement _element;
    private readonly Style _style;
    private DispatcherTimer? _timer;

    public StyleForwarder(FrameworkElement element, Style style)
    {
        _element = element;
        _style = style;
    }

    public void Forward(object? sender, TArgs args)
    {
        _ = sender;
        _ = args;

        TriggerSupport.Apply(_element, _style, active: true);

        _timer?.Stop();
        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(EventTrigger.GetDuration(_element), 1)),
        };
        _timer.Tick += (_, _) =>
        {
            _timer?.Stop();
            TriggerSupport.Apply(_element, _style, active: false);
        };
        _timer.Start();
    }

    /// <summary>
    /// Stops the pending removal timer; called when the trigger is detached from the element.
    /// </summary>
    public override void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }
}
