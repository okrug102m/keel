using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Keel.Behaviors;

/// <summary>
/// Keeps a list scrolled to its last item: <c>keel:ScrollToEnd.Enabled="True"</c>. It listens to the items
/// collection and to changes of the source itself, and unsubscribes when the control leaves the tree.
/// </summary>
public static class ScrollToEnd
{
    private const double DefaultTolerance = 48;

    /// <summary>Turns the behaviour on.</summary>
    public static readonly AttachedProperty<bool> EnabledProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Enabled");

    /// <summary>
    /// Scrolls only when the list is already at its end, so reading somewhere above does not jump away.
    /// </summary>
    public static readonly AttachedProperty<bool> OnlyWhenAtBottomProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("OnlyWhenAtBottom");

    /// <summary>Distance from the end that still counts as the end.</summary>
    public static readonly AttachedProperty<double> ToleranceProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, double>("Tolerance", defaultValue: DefaultTolerance);

    static ScrollToEnd()
    {
        EnabledProperty.Changed.AddClassHandler<Control>(OnEnabledChanged);
    }

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(AvaloniaObject target) => target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(AvaloniaObject target, bool value) => target.SetValue(EnabledProperty, value);

    /// <summary>Reads the flag.</summary>
    public static bool GetOnlyWhenAtBottom(AvaloniaObject target) => target.GetValue(OnlyWhenAtBottomProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetOnlyWhenAtBottom(AvaloniaObject target, bool value) => target.SetValue(OnlyWhenAtBottomProperty, value);

    /// <summary>Reads the tolerance.</summary>
    public static double GetTolerance(AvaloniaObject target) => target.GetValue(ToleranceProperty);

    /// <summary>Sets the tolerance.</summary>
    public static void SetTolerance(AvaloniaObject target, double value) => target.SetValue(ToleranceProperty, value);

    private static void OnEnabledChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        BehaviorSupport.Replace(control, typeof(ScrollToEnd), () =>
        {
            if (!args.GetNewValue<bool>() || control is not ItemsControl items)
            {
                return null;
            }

            var active = true;
            var pending = false;
            ScrollViewer? viewer = null;

            // The template is applied once, so the viewer is looked up once and only re-resolved when a theme
            // change has replaced it.
            ScrollViewer? viewerNow()
            {
                if (viewer is null || !viewer.IsAttachedToVisualTree())
                {
                    viewer = control.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
                }

                return viewer;
            }

            void scroll()
            {
                if (pending)
                {
                    return;
                }

                pending = true;

                // A new item stretches the extent during the next layout pass: scrolling now stops one item short.
                Dispatcher.UIThread.Post(
                  () =>
                  {
                      pending = false;

                      if (active && viewerNow() is { } scrollViewer)
                      {
                          ScrollToLast(control, scrollViewer);
                      }
                  },
                  DispatcherPriority.Loaded);
            }

            void itemsChanged(object? sender, NotifyCollectionChangedEventArgs change)
            {
                _ = sender;
                _ = change;

                scroll();
            }

            INotifyCollectionChanged? followed = null;

            void follow(object? source)
            {
                if (followed is not null)
                {
                    followed.CollectionChanged -= itemsChanged;
                    followed = null;
                }

                if (source is INotifyCollectionChanged observable)
                {
                    followed = observable;
                    observable.CollectionChanged += itemsChanged;
                }
            }

            void sourceChanged(object? sender, AvaloniaPropertyChangedEventArgs change)
            {
                _ = sender;

                if (change.Property == ItemsControl.ItemsSourceProperty)
                {
                    follow(change.NewValue);
                    scroll();
                }
            }

            follow(items.ItemsSource);
            items.PropertyChanged += sourceChanged;
            scroll();

            return new ActionSubscription(() =>
            {
                active = false;

                if (followed is not null)
                {
                    followed.CollectionChanged -= itemsChanged;
                    followed = null;
                }

                items.PropertyChanged -= sourceChanged;
            });
        });
    }

    private static void ScrollToLast(Control control, ScrollViewer scrollViewer)
    {
        // The user is reading above: do not pull the feed down until they return to the end themselves.
        if (GetOnlyWhenAtBottom(control)
          && scrollViewer.Offset.Y + scrollViewer.Viewport.Height < scrollViewer.Extent.Height - GetTolerance(control))
        {
            return;
        }

        scrollViewer.ScrollToEnd();
    }
}
