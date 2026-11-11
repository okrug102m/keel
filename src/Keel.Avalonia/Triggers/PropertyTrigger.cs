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

    static PropertyTrigger()
    {
        PropertyProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        EqualProperty.Changed.AddClassHandler<Control>((control, _) => Evaluate(control));
        StyleProperty.Changed.AddClassHandler<Control>((control, args) =>
        {
            if (args.OldValue is Style previous)
            {
                _ = control.Styles.Remove(previous);
            }

            Evaluate(control);
        });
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
        Behaviors.BehaviorSupport.Release(control);

        if (GetProperty(control) is not { Length: > 0 } propertyName)
        {
            return;
        }

        var property = AvaloniaPropertyRegistry.Instance.FindRegistered(control.GetType(), propertyName);

        if (property == null)
        {
            return;
        }

        var subscription = control.GetObservable(property)
          .Subscribe(new Observer(_ => Evaluate(control)));

        Behaviors.BehaviorSupport.Track(control, subscription);
    }

    private static void Evaluate(Control control)
    {
        if (GetStyle(control) is not { } style || GetProperty(control) is not { Length: > 0 } propertyName)
        {
            return;
        }

        var property = AvaloniaPropertyRegistry.Instance.FindRegistered(control.GetType(), propertyName);

        if (property == null)
        {
            return;
        }

        TriggerSupport.Apply(control, style, TriggerSupport.AreEqual(control.GetValue(property), GetEqual(control)));
    }

    private sealed class Observer : IObserver<object?>
    {
        private readonly Action<object?> _onNext;

        public Observer(Action<object?> onNext) => _onNext = onNext;

        public void OnCompleted() { }

        public void OnError(Exception error) { }

        public void OnNext(object? value) => _onNext(value);
    }
}
