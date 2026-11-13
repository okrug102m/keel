using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Keel.Behaviors;

/// <summary>
/// Brings an item into view when it becomes the attached value:
/// <c>keel:ScrollToItem.Value="{Binding SelectedItem}"</c>. The target is the visual that shows the item, so
/// the behavior works with a list, a tree or any templated panel; it centres the item in the viewport and
/// never starts a timer — the container is looked up now and, when the layout has not created it yet, after
/// the next layout pass.
/// </summary>
public static class ScrollToItem
{
    /// <summary>Item that has to be visible; leave the value <c>null</c> to ignore it.</summary>
    public static readonly DependencyProperty ValueProperty =
      DependencyProperty.RegisterAttached("Value", typeof(object), typeof(ScrollToItem), new PropertyMetadata(null, OnChanged));

    /// <summary>Reads the item.</summary>
    public static object? GetValue(DependencyObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the item.</summary>
    public static void SetValue(DependencyObject target, object? value) => target.SetValue(ValueProperty, value);

    private static void OnChanged(DependencyObject target, DependencyPropertyChangedEventArgs args)
    {
        if (target is not FrameworkElement element || args.NewValue is not { } item)
        {
            return;
        }

        if (BringIntoView(element, item))
        {
            return;
        }

        // Контейнер элемента появляется на проходе раскладки: прокручиваем после него.
        _ = element.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => BringIntoView(element, item)));
    }

    private static bool BringIntoView(DependencyObject root, object item)
    {
        var viewer = root as ScrollViewer ?? FindViewer(root);

        if (viewer == null)
        {
            return false;
        }

        foreach (var descendant in Descendants(root))
        {
            if (descendant is not FrameworkElement element
              || !ReferenceEquals(element.DataContext, item)
              || !viewer.IsAncestorOf(element))
            {
                continue;
            }

            var position = element.TransformToAncestor(viewer).Transform(default(Point));

            // Смещение считается вручную: BringIntoView зависит от окна, а поведение должно работать и в
            // списке внутри панели. Элемент ставится в центр видимой части, как это делает браузер.
            var centered = viewer.VerticalOffset + position.Y - ((viewer.ViewportHeight - element.ActualHeight) / 2);
            var limit = Math.Max(0, viewer.ExtentHeight - viewer.ViewportHeight);

            viewer.ScrollToVerticalOffset(Math.Clamp(centered, 0, limit));
            return true;
        }

        return false;
    }

    private static ScrollViewer? FindViewer(DependencyObject root)
    {
        foreach (var descendant in Descendants(root))
        {
            if (descendant is ScrollViewer viewer)
            {
                return viewer;
            }
        }

        return null;
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        var count = VisualTreeHelper.GetChildrenCount(root);

        for (var index = 0; index < count; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);

            yield return child;

            foreach (var descendant in Descendants(child))
            {
                yield return descendant;
            }
        }
    }
}
