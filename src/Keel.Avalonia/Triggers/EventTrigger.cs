using System.Diagnostics.CodeAnalysis;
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
      "Aot",
      "IL3050",
      Justification = "EventHook refuses to run without dynamic code, so the trimming-safe path stays explicit.")]
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "EventHook refuses to run without dynamic code, so the trimming-safe path stays explicit.")]
    private static void Rewire(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, typeof(EventTrigger), () =>
        {
            if (GetEvent(control) is not { Length: > 0 } name || GetStyle(control) is not { } style)
            {
                return null;
            }

            var subscription = Behaviors.EventHook.Subscribe(
              control,
              name,
              typeof(StyleForwarder<>),
              [style],
              out var forwarder);

            return new Behaviors.ActionSubscription(() =>
            {
                subscription.Dispose();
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

        // One timer per forwarder: an event that comes often must not allocate a timer per event.
        _timer ??= CreateTimer();

        var duration = TimeSpan.FromMilliseconds(Math.Max(EventTrigger.GetDuration(_control), 1));

        if (_timer.Interval != duration)
        {
            _timer.Interval = duration;
        }

        // Restarting is what keeps the style while the events keep coming.
        _timer.Stop();
        _timer.Start();
    }

    private DispatcherTimer CreateTimer()
    {
        var timer = new DispatcherTimer();
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            TriggerSupport.Apply(_control, _style, active: false);
        };

        return timer;
    }

    public override void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }
}
