using System.Collections.Specialized;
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
        if (target is not ItemsControl items || args.NewValue is not true)
        {
            return;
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

        if (items.ItemsSource is INotifyCollectionChanged observable)
        {
            observable.CollectionChanged += itemsChanged;
            BehaviorSupport.OnUnloaded(items, () => observable.CollectionChanged -= itemsChanged);
        }

        items.SizeChanged += sizeChanged;
        BehaviorSupport.OnUnloaded(items, () => items.SizeChanged -= sizeChanged);

        scroll();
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
