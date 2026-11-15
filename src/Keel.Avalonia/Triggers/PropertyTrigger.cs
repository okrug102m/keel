using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// Applies a style while a property of the control itself has the expected value:
/// <c>keel:PropertyTrigger.Property="IsPointerOver" keel:PropertyTrigger.Equal="True"</c>. It observes the
/// property, so it never polls and never allocates on a frame.
/// </summary>
public static class PropertyTrigger
{
    /// <summary>Name of the control property to watch.</summary>
    public static readonly AttachedProperty<string?> PropertyProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, string?>("Property");

    /// <summary>Expected value.</summary>
    public static readonly AttachedProperty<object?> EqualProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Equal");

    /// <summary>Style applied while the property has the expected value.</summary>
    public static readonly AttachedProperty<Style?> StyleProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Style?>("Style");

    private static readonly object ObservationKey = typeof(PropertyTrigger);
    private static readonly object StyleKey = (typeof(PropertyTrigger), "Style");

    static PropertyTrigger()
    {
        PropertyProperty.Changed.AddClassHandler<Control>((control, _) =>
        {
            Rewire(control);
            Evaluate(control);
        });
        EqualProperty.Changed.AddClassHandler<Control>((control, _) => ApplyCurrentStyle(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
    }

    /// <summary>Reads the watched property name.</summary>
    public static string? GetProperty(AvaloniaObject target) => target.GetValue(PropertyProperty);

    /// <summary>Sets the watched property name.</summary>
    public static void SetProperty(AvaloniaObject target, string? value) => target.SetValue(PropertyProperty, value);

    /// <summary>Reads the expected value.</summary>
    public static object? GetEqual(AvaloniaObject target) => target.GetValue(EqualProperty);

    /// <summary>Sets the expected value.</summary>
    public static void SetEqual(AvaloniaObject target, object? value) => target.SetValue(EqualProperty, value);

    /// <summary>Reads the style.</summary>
    public static Style? GetStyle(AvaloniaObject target) => target.GetValue(StyleProperty);

    /// <summary>Sets the style.</summary>
    public static void SetStyle(AvaloniaObject target, Style? value) => target.SetValue(StyleProperty, value);

    private static void Rewire(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, ObservationKey, () =>
        {
            var property = FindProperty(control);

            if (property is null)
            {
                return null;
            }

            return control
              .GetObservable(property)
              .Subscribe(new Observer(_ => ApplyCurrentStyle(control)));
        });
    }

    private static void Evaluate(Control control)
    {
        Behaviors.BehaviorSupport.Replace(control, StyleKey, () =>
        {
            if (GetStyle(control) is not { } style)
            {
                return null;
            }

            ApplyCurrentStyle(control);
            return new Behaviors.ActionSubscription(() => TriggerSupport.Apply(control, style, active: false));
        });
    }

    private static void ApplyCurrentStyle(Control control)
    {
        var property = FindProperty(control);

        if (GetStyle(control) is not { } style || property is null)
        {
            return;
        }

        TriggerSupport.Apply(control, style, TriggerSupport.AreEqual(control.GetValue(property), GetEqual(control)));
    }

    private static AvaloniaProperty? FindProperty(Control control)
    {
        if (GetProperty(control) is not { Length: > 0 } propertyName)
        {
            return null;
        }

        // A misspelt name would leave the trigger watching nothing at all, so it is an error, not a no-op.
        return AvaloniaPropertyRegistry.Instance.FindRegistered(control.GetType(), propertyName)
          ?? throw new InvalidOperationException(
            $"{control.GetType().Name} has no property named '{propertyName}': PropertyTrigger would never apply.");
    }

    private sealed class Observer : IObserver<object?>
    {
        private readonly Action<object?> _onNext;

        public Observer(Action<object?> onNext) => _onNext = onNext;

        public void OnCompleted() { }

        // The stream of a property ends here only when the framework itself failed, so the error reaches the
        // receiver the application configured; without one it still shows up in the debug output instead of
        // looking like a trigger that simply never fires.
        public void OnError(Exception error)
        {
            if (KeelRuntime.UnhandledError is { } receiver)
            {
                receiver(error);
                return;
            }

            Trace.TraceError($"PropertyTrigger stopped following a property: {error}");
        }

        public void OnNext(object? value) => _onNext(value);
    }
}
