using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Keel.Behaviors;

/// <summary>
/// Keeps a list scrolled to its last item: <c>keel:ScrollToEnd.Enabled="True"</c>. It follows the items
/// collection and the scroll viewer's own extent, so a virtualised list still lands on the last item.
/// </summary>
public static class ScrollToEnd
{
    private const double DefaultTolerance = 48;

    /// <summary>Turns the behaviour on.</summary>
    public static readonly DependencyProperty EnabledProperty =
      DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(ScrollToEnd), new PropertyMetadata(false, OnChanged));

    /// <summary>
    /// Scrolls only when the list is already at its end, so reading somewhere above does not jump away.
    /// </summary>
    public static readonly DependencyProperty OnlyWhenAtBottomProperty =
      DependencyProperty.RegisterAttached("OnlyWhenAtBottom", typeof(bool), typeof(ScrollToEnd), new PropertyMetadata(false));

    /// <summary>Distance from the end, in device-independent units, that still counts as the end.</summary>
    public static readonly DependencyProperty ToleranceProperty =
      DependencyProperty.RegisterAttached("Tolerance", typeof(double), typeof(ScrollToEnd), new PropertyMetadata(DefaultTolerance));

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);

    /// <summary>Reads the flag.</summary>
    public static bool GetOnlyWhenAtBottom(DependencyObject target) => (bool)target.GetValue(OnlyWhenAtBottomProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetOnlyWhenAtBottom(DependencyObject target, bool value) => target.SetValue(OnlyWhenAtBottomProperty, value);

    /// <summary>Reads the tolerance.</summary>
    public static double GetTolerance(DependencyObject target) => (double)target.GetValue(ToleranceProperty);

    /// <summary>Sets the tolerance.</summary>
    public static void SetTolerance(DependencyObject target, double value) => target.SetValue(ToleranceProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not ItemsControl items)
        {
            return;
        }

        BehaviorSupport.Replace(items, typeof(ScrollToEnd), () =>
        {
            if (args.NewValue is not true)
            {
                return null;
            }

            void scroll()
            {
                var viewer = FindViewer(items);

                if (viewer == null)
                {
                    return;
                }

                // Пользователь читает выше: не уводим ленту вниз, пока он сам не вернётся к концу.
                if (GetOnlyWhenAtBottom(items)
                  && viewer.VerticalOffset + viewer.ViewportHeight < viewer.ExtentHeight - GetTolerance(items))
                {
                    return;
                }

                viewer.ScrollToEnd();
            }

            void itemsChanged(object? sender, NotifyCollectionChangedEventArgs change)
            {
                _ = sender;
                _ = change;

                scroll();
            }

            void sizeChanged(object sender, SizeChangedEventArgs sizeArgs)
            {
                _ = sender;
                _ = sizeArgs;

                scroll();
            }

            INotifyCollectionChanged? followed = null;

            void follow(object? source)
            {
                if (followed != null)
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

            var sourceDescriptor = DependencyPropertyDescriptor.FromProperty(
              ItemsControl.ItemsSourceProperty,
              typeof(ItemsControl));

            void sourceChanged(object? sender, EventArgs changed)
            {
                _ = sender;
                _ = changed;

                follow(items.ItemsSource);
                scroll();
            }

            follow(items.ItemsSource);
            sourceDescriptor?.AddValueChanged(items, sourceChanged);
            items.SizeChanged += sizeChanged;
            scroll();

            return new ActionSubscription(() =>
            {
                if (followed != null)
                {
                    followed.CollectionChanged -= itemsChanged;
                    followed = null;
                }

                sourceDescriptor?.RemoveValueChanged(items, sourceChanged);
                items.SizeChanged -= sizeChanged;
            });
        });
    }

    private static ScrollViewer? FindViewer(DependencyObject root)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(root); index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);

            if (child is ScrollViewer viewer)
            {
                return viewer;
            }

            if (FindViewer(child) is { } found)
            {
                return found;
            }
        }

        return null;
    }
}
