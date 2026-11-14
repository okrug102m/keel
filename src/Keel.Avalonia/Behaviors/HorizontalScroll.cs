using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Keel.Behaviors;

/// <summary>
/// Scrolls a horizontal strip when the button is clicked:
/// <c>keel:HorizontalScroll.Direction="Right"</c> on the arrow button. The viewer is taken from
/// <c>keel:HorizontalScroll.Target</c> or, when it is not set, from the nearest ancestor
/// <see cref="ScrollViewer"/>; the step is <c>keel:HorizontalScroll.Step</c> or 90% of the visible width.
/// </summary>
/// <remarks>
/// The offset is clamped to the scrollable range, so the strip simply stops at the end. The button scrolls
/// now, without animation, and nothing is started on a timer.
/// </remarks>
public static class HorizontalScroll
{
    /// <summary>Part of the visible width a button scrolls when <c>Step</c> is not set.</summary>
    private const double DefaultViewportShare = 0.9;

    /// <summary>Direction of the move; <see cref="HorizontalScrollDirection.None"/> turns the behavior off.</summary>
    public static readonly AttachedProperty<HorizontalScrollDirection> DirectionProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, HorizontalScrollDirection>("Direction");

    /// <summary>Distance in pixels; zero or less means 90% of the visible width.</summary>
    public static readonly AttachedProperty<double> StepProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, double>("Step");

    /// <summary>Viewer to scroll; when it is <c>null</c>, the nearest ancestor <see cref="ScrollViewer"/> is used.</summary>
    public static readonly AttachedProperty<ScrollViewer?> TargetProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, ScrollViewer?>("Target");

    static HorizontalScroll()
    {
        DirectionProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        StepProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
        TargetProperty.Changed.AddClassHandler<Control>((control, _) => Rewire(control));
    }

    /// <summary>Reads the direction.</summary>
    public static HorizontalScrollDirection GetDirection(AvaloniaObject target) => target.GetValue(DirectionProperty);

    /// <summary>Sets the direction.</summary>
    public static void SetDirection(AvaloniaObject target, HorizontalScrollDirection value) =>
      target.SetValue(DirectionProperty, value);

    /// <summary>Reads the step.</summary>
    public static double GetStep(AvaloniaObject target) => target.GetValue(StepProperty);

    /// <summary>Sets the step.</summary>
    public static void SetStep(AvaloniaObject target, double value) => target.SetValue(StepProperty, value);

    /// <summary>Reads the viewer.</summary>
    public static ScrollViewer? GetTarget(AvaloniaObject target) => target.GetValue(TargetProperty);

    /// <summary>Sets the viewer.</summary>
    public static void SetTarget(AvaloniaObject target, ScrollViewer? value) => target.SetValue(TargetProperty, value);

    private static void Rewire(Control control)
    {
        BehaviorSupport.Replace(control, typeof(HorizontalScroll), () =>
        {
            if (control is not Button || GetDirection(control) == HorizontalScrollDirection.None)
            {
                return null;
            }

            void clicked(object? sender, RoutedEventArgs args)
            {
                _ = sender;
                _ = args;

                Move(control);
            }

            control.AddHandler(Button.ClickEvent, clicked);

            return new ActionSubscription(() => control.RemoveHandler(Button.ClickEvent, clicked));
        });
    }

    private static void Move(Control control)
    {
        var viewer = GetTarget(control)
          ?? control.GetVisualAncestors().OfType<ScrollViewer>().FirstOrDefault();

        if (viewer is null)
        {
            return;
        }

        var step = GetStep(control);

        if (step <= 0)
        {
            step = viewer.Viewport.Width * DefaultViewportShare;
        }

        var delta = GetDirection(control) == HorizontalScrollDirection.Left ? -step : step;
        var limit = Math.Max(0, viewer.Extent.Width - viewer.Viewport.Width);

        viewer.Offset = new Vector(Math.Clamp(viewer.Offset.X + delta, 0, limit), viewer.Offset.Y);
    }
}
