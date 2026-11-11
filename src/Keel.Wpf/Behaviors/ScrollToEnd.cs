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
    /// <summary>Turns the behaviour on.</summary>
    public static readonly DependencyProperty EnabledProperty =
      DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(ScrollToEnd), new PropertyMetadata(false, OnChanged));

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(DependencyObject target) => (bool)target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(DependencyObject target, bool value) => target.SetValue(EnabledProperty, value);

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

                viewer?.ScrollToEnd();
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
