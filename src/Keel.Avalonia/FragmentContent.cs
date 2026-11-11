using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Base for controls that render a fragment. The fragment comes from the <see cref="IFragmentService"/>
/// of the scope that owns the nearest view model, so a fragment lives exactly as long as its screen.
/// </summary>
public abstract class FragmentContent : ContentControl
{
    /// <summary>
    /// Resolves the fragment and puts it into <see cref="ContentControl.Content"/>.
    /// </summary>
    protected abstract void Update();

    /// <summary>
    /// Releases subscriptions, if <see cref="Update"/> made any.
    /// </summary>
    protected virtual void Detach()
    {
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Update();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Detach();
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DataContextProperty)
        {
            Detach();
            Update();
        }
    }

    /// <summary>
    /// Service of the nearest managed view model up the tree, or <c>null</c>.
    /// </summary>
    protected IFragmentService? FindFragmentService()
    {
        for (StyledElement? current = this; current != null; current = current.Parent)
        {
            if (current.DataContext is IInternalManagedObject managed)
            {
                return managed.Services.GetService<IFragmentService>();
            }
        }

        return null;
    }
}
