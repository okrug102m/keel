using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Behaviors;

/// <summary>
/// Shows a control only while the condition holds: <c>keel:VisibleWhen.Value="{Binding IsReady}"</c>.
/// </summary>
/// <remarks>
/// <see cref="ClassProperty"/> puts the shape of the host into the same condition:
/// <c>keel:VisibleWhen.Class="Wide"</c> hides the control while the host shows another
/// <see cref="SizeClass"/>, so a view keeps its parts in one markup instead of one wrapper per shape.
/// </remarks>
public static class VisibleWhen
{
    /// <summary>Condition that makes the control visible.</summary>
    public static readonly AttachedProperty<bool> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Value", defaultValue: true);

    /// <summary>Size class the control belongs to; <c>null</c> keeps the control in every class.</summary>
    public static readonly AttachedProperty<SizeClass?> ClassProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, SizeClass?>("Class");

    /// <summary>Feature the control needs; <c>null</c> keeps the control wherever the application runs.</summary>
    public static readonly AttachedProperty<Capability?> CapabilityProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Capability?>("Capability");

    static VisibleWhen()
    {
        ValueProperty.Changed.AddClassHandler<Control>(
          (control, args) => control.IsVisible = args.GetNewValue<bool>() && Matches(control));

        ClassProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));

        CapabilityProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));

        // Both of these are inherited, so a change of the host arrives at every control below.
        Adaptive.ClassProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
        Capabilities.SupportedProperty.Changed.AddClassHandler<Control>((control, _) => Apply(control));
    }

    /// <summary>Reads the condition.</summary>
    public static bool GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the condition.</summary>
    public static void SetValue(AvaloniaObject target, bool value) => target.SetValue(ValueProperty, value);

    /// <summary>Reads the class the control belongs to.</summary>
    public static SizeClass? GetClass(AvaloniaObject target) => target.GetValue(ClassProperty);

    /// <summary>Sets the class the control belongs to.</summary>
    public static void SetClass(AvaloniaObject target, SizeClass? value) => target.SetValue(ClassProperty, value);

    /// <summary>Reads the feature the control needs.</summary>
    public static Capability? GetCapability(AvaloniaObject target) => target.GetValue(CapabilityProperty);

    /// <summary>Sets the feature the control needs.</summary>
    public static void SetCapability(AvaloniaObject target, Capability? value) =>
      target.SetValue(CapabilityProperty, value);

    private static bool Matches(Control control) =>
      (GetClass(control) is not { } expected || expected == Adaptive.GetClass(control))
      && (GetCapability(control) is not { } needed || Capabilities.Supports(control, needed));

    private static void Apply(Control control)
    {
        // The inherited change reaches the whole tree, and a control that names neither is not touched.
        if (!control.IsSet(ClassProperty) && !control.IsSet(CapabilityProperty))
        {
            return;
        }

        control.IsVisible = GetValue(control) && Matches(control);
    }
}
