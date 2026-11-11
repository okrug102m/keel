using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;

namespace Keel.Behaviors;

/// <summary>
/// Keeps a list scrolled to its last item: <c>keel:ScrollToEnd.Enabled="True"</c>. It listens to the items
/// collection and to changes of the source itself, and unsubscribes when the control leaves the tree.
/// </summary>
public static class ScrollToEnd
{
    /// <summary>Turns the behaviour on.</summary>
    public static readonly AttachedProperty<bool> EnabledProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, bool>("Enabled");

    static ScrollToEnd()
    {
        EnabledProperty.Changed.AddClassHandler<Control>(OnEnabledChanged);
    }

    /// <summary>Reads the flag.</summary>
    public static bool GetEnabled(AvaloniaObject target) => target.GetValue(EnabledProperty);

    /// <summary>Sets the flag.</summary>
    public static void SetEnabled(AvaloniaObject target, bool value) => target.SetValue(EnabledProperty, value);

    private static void OnEnabledChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        BehaviorSupport.Release(control);

        if (!args.GetNewValue<bool>() || control is not ItemsControl items)
        {
            return;
        }

        void scroll() => ScrollToLast(control);

        void follow(object? source)
        {
            if (source is INotifyCollectionChanged observable)
            {
                observable.CollectionChanged += itemsChanged;
                BehaviorSupport.Track(items, new ActionSubscription(() => observable.CollectionChanged -= itemsChanged));
            }
        }

        void itemsChanged(object? sender, NotifyCollectionChangedEventArgs change)
        {
            _ = sender;
            _ = change;

            scroll();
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
        BehaviorSupport.Track(items, new ActionSubscription(() => items.PropertyChanged -= sourceChanged));

        scroll();
    }

    private static void ScrollToLast(Control control)
    {
        var scrollViewer = control.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

        scrollViewer?.ScrollToEnd();
    }
}
