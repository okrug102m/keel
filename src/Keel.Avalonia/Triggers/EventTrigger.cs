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
        Behaviors.BehaviorSupport.Release(control);

        if (GetEvent(control) is not { Length: > 0 } name || GetStyle(control) is not { } style)
        {
            return;
        }

        var eventInfo = control.GetType().GetEvent(name, BindingFlags.Instance | BindingFlags.Public);

        if (eventInfo?.EventHandlerType is null)
        {
            return;
        }

        EventHandler handler = (_, _) =>
        {
            TriggerSupport.Apply(control, style, active: true);

            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(Math.Max(GetDuration(control), 1)) };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                TriggerSupport.Apply(control, style, active: false);
            };
            timer.Start();
        };

        eventInfo.AddEventHandler(control, handler);
        Behaviors.BehaviorSupport.Track(
          control,
          new Behaviors.ActionSubscription(() => eventInfo.RemoveEventHandler(control, handler)));
    }
}
