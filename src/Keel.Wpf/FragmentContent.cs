using System.Windows.Controls;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Base for controls that render a fragment. The service comes from the data context of the control,
/// which is inherited from the screen, so a fragment lives exactly as long as its screen.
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
    /// Service <typeparamref name="T"/> of the managed view model in the data context, or <c>null</c>
    /// when the data context is not a framework object.
    /// </summary>
    protected T? FindService<T>() where T : class
    {
        return DataContext is IInternalManagedObject managed ? managed.Services.GetService<T>() : null;
    }
}
