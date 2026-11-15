using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Keel.Views;

/// <summary>
/// Publishes the shape of the place a screen is shown in — its <see cref="SizeClass"/> and its
/// <see cref="Orientation"/> — so a style, a trigger or a behavior reads one value instead of every section
/// measuring itself: <c>keel:VisibleWhen.Class="Wide"</c>.
/// </summary>
/// <remarks>
/// <para>
/// The values are inherited down the visual tree: <see cref="ApplicationRoot"/> publishes them once from the
/// size it is measured with, and everything below reads them without a wrapper of its own. A view that is
/// hosted elsewhere, by a test for one, publishes them itself.
/// </para>
/// <para>
/// They are read from the tree rather than from the platform: a phone in landscape, a narrow desktop window
/// and a tablet in split screen are the same case, so a view never asks which operating system it runs on.
/// </para>
/// </remarks>
public static class Adaptive
{
    /// <summary>
    /// Identifies the size class of the place the control is shown in; <see cref="SizeClass.Compact"/> until a
    /// host publishes another one.
    /// </summary>
    public static readonly AttachedProperty<SizeClass> ClassProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, SizeClass>("Class", inherits: true);

    /// <summary>
    /// Identifies the orientation of the place the control is shown in; <see cref="Orientation.Horizontal"/>
    /// until a host publishes another one.
    /// </summary>
    public static readonly AttachedProperty<Orientation> OrientationProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Orientation>(
        "Orientation",
        inherits: true,
        defaultValue: Orientation.Horizontal);

    /// <summary>Reads the size class of the control.</summary>
    /// <param name="target">Control in the tree of a host.</param>
    /// <returns>The class the host published, or <see cref="SizeClass.Compact"/> when nothing did.</returns>
    public static SizeClass GetClass(AvaloniaObject target) => target.GetValue(ClassProperty);

    /// <summary>Sets the size class; a host publishes it once and its descendants inherit it.</summary>
    /// <param name="target">Control that owns the subtree.</param>
    /// <param name="value">Class of the place that control is shown in.</param>
    public static void SetClass(AvaloniaObject target, SizeClass value) => target.SetValue(ClassProperty, value);

    /// <summary>Reads the orientation of the control.</summary>
    /// <param name="target">Control in the tree of a host.</param>
    /// <returns>The orientation the host published.</returns>
    public static Orientation GetOrientation(AvaloniaObject target) => target.GetValue(OrientationProperty);

    /// <summary>Sets the orientation; a host publishes it once and its descendants inherit it.</summary>
    /// <param name="target">Control that owns the subtree.</param>
    /// <param name="value">Orientation of the place that control is shown in.</param>
    public static void SetOrientation(AvaloniaObject target, Orientation value) =>
      target.SetValue(OrientationProperty, value);
}
