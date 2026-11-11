using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Base for controls that render a fragment. The service comes from the data context of the control,
/// which is inherited from the screen, so a fragment lives exactly as long as its screen.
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
    /// Service <typeparamref name="T"/> of the managed view model in the data context, or <c>null</c>
    /// when the data context is not a framework object.
    /// </summary>
    protected T? FindService<T>() where T : class
    {
        return DataContext is IInternalManagedObject managed ? managed.Services.GetService<T>() : null;
    }
}
