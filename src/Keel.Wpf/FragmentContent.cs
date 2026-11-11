using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Base for controls that render a fragment. The fragment comes from the <see cref="IFragmentService"/>
/// of the scope that owns the nearest view model, so a fragment lives exactly as long as its screen.
/// </summary>
public abstract class FragmentContent : ContentControl
{
    protected FragmentContent()
    {
        Loaded += (_, _) => Update();
        Unloaded += (_, _) => Detach();
        DataContextChanged += (_, _) =>
        {
            Detach();
            Update();
        };
    }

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

    /// <summary>
    /// Service of the nearest managed view model up the tree, or <c>null</c>.
    /// </summary>
    protected IFragmentService? FindFragmentService()
    {
        for (DependencyObject? current = this; current != null; current = ParentOf(current))
        {
            if (current is FrameworkElement { DataContext: IInternalManagedObject managed })
            {
                return managed.Services.GetService<IFragmentService>();
            }
        }

        return null;
    }

    private static DependencyObject? ParentOf(DependencyObject element)
    {
        return LogicalTreeHelper.GetParent(element)
          ?? (element is Visual or Visual3D ? VisualTreeHelper.GetParent(element) : null);
    }
}
