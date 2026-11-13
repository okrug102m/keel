using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Media3D;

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
    public static readonly DependencyProperty DirectionProperty =
      DependencyProperty.RegisterAttached("Direction", typeof(HorizontalScrollDirection), typeof(HorizontalScroll), new PropertyMetadata(HorizontalScrollDirection.None, OnChanged));

    /// <summary>Distance in pixels; zero or less means 90% of the visible width.</summary>
    public static readonly DependencyProperty StepProperty =
      DependencyProperty.RegisterAttached("Step", typeof(double), typeof(HorizontalScroll), new PropertyMetadata(0.0, OnChanged));

    /// <summary>Viewer to scroll; when it is <c>null</c>, the nearest ancestor <see cref="ScrollViewer"/> is used.</summary>
    public static readonly DependencyProperty TargetProperty =
      DependencyProperty.RegisterAttached("Target", typeof(ScrollViewer), typeof(HorizontalScroll), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the direction.</summary>
    public static HorizontalScrollDirection GetDirection(DependencyObject target) => (HorizontalScrollDirection)target.GetValue(DirectionProperty);

    /// <summary>Sets the direction.</summary>
    public static void SetDirection(DependencyObject target, HorizontalScrollDirection value) => target.SetValue(DirectionProperty, value);

    /// <summary>Reads the step.</summary>
    public static double GetStep(DependencyObject target) => (double)target.GetValue(StepProperty);

    /// <summary>Sets the step.</summary>
    public static void SetStep(DependencyObject target, double value) => target.SetValue(StepProperty, value);

    /// <summary>Reads the viewer.</summary>
    public static ScrollViewer? GetTarget(DependencyObject target) => (ScrollViewer?)target.GetValue(TargetProperty);

    /// <summary>Sets the viewer.</summary>
    public static void SetTarget(DependencyObject target, ScrollViewer? value) => target.SetValue(TargetProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not Control control)
        {
            return;
        }

        BehaviorSupport.Replace(control, typeof(HorizontalScroll), () =>
        {
            if (control is not ButtonBase || GetDirection(control) == HorizontalScrollDirection.None)
            {
                return null;
            }

            // Один и тот же делегат в подписке и в отписке: новый объект делегата не снял бы обработчик.
            RoutedEventHandler clicked = (sender, args) =>
            {
                _ = sender;
                _ = args;

                Move(control);
            };

            control.AddHandler(ButtonBase.ClickEvent, clicked);

            return new ActionSubscription(() => control.RemoveHandler(ButtonBase.ClickEvent, clicked));
        });
    }

    private static void Move(Control control)
    {
        var viewer = GetTarget(control) ?? FindViewer(control);

        if (viewer == null)
        {
            return;
        }

        var step = GetStep(control);

        if (step <= 0)
        {
            step = viewer.ViewportWidth * DefaultViewportShare;
        }

        var delta = GetDirection(control) == HorizontalScrollDirection.Left ? -step : step;
        var limit = Math.Max(0, viewer.ExtentWidth - viewer.ViewportWidth);

        viewer.ScrollToHorizontalOffset(Math.Clamp(viewer.HorizontalOffset + delta, 0, limit));
    }

    private static ScrollViewer? FindViewer(DependencyObject? node)
    {
        while (node != null)
        {
            if (node is ScrollViewer viewer)
            {
                return viewer;
            }

            node = node is Visual or Visual3D
              ? VisualTreeHelper.GetParent(node)
              : LogicalTreeHelper.GetParent(node);
        }

        return null;
    }
}
