using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;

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
    public static readonly AttachedProperty<object?> ValueProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, object?>("Value");

    static ScrollToItem()
    {
        ValueProperty.Changed.AddClassHandler<Control>(OnValueChanged);
    }

    /// <summary>Reads the item.</summary>
    public static object? GetValue(AvaloniaObject target) => target.GetValue(ValueProperty);

    /// <summary>Sets the item.</summary>
    public static void SetValue(AvaloniaObject target, object? value) => target.SetValue(ValueProperty, value);

    private static void OnValueChanged(Control control, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.GetNewValue<object?>() is not { } item)
        {
            return;
        }

        if (BringIntoView(control, item))
        {
            return;
        }

        // Контейнер элемента появляется на проходе раскладки: прокручиваем следующим проходом.
        Dispatcher.UIThread.Post(() => BringIntoView(control, item));
    }

    private static bool BringIntoView(Control control, object item)
    {
        var target = control
          .GetVisualDescendants()
          .OfType<Control>()
          .FirstOrDefault(candidate => ReferenceEquals(candidate.DataContext, item));

        var viewer = control as ScrollViewer
          ?? control.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

        if (target is null || viewer is null || target.TranslatePoint(default, viewer) is not { } position)
        {
            return false;
        }

        // Смещение считается вручную: BringIntoView зависит от TopLevel, а поведение должно работать и
        // в списке внутри панели. Элемент ставится в центр видимой части, как это делает браузер.
        var centered = viewer.Offset.Y + position.Y - ((viewer.Viewport.Height - target.Bounds.Height) / 2);
        var limit = Math.Max(0, viewer.Extent.Height - viewer.Viewport.Height);

        viewer.Offset = new Vector(viewer.Offset.X, Math.Clamp(centered, 0, limit));
        return true;
    }
}
