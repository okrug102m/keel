using Keel.Abstractions;
using Keel.Models;

namespace Keel.ViewModels;

/// <summary>
/// Base class for screens managed by <see cref="INavigationService"/>.
/// </summary>
public abstract class ViewModel : ManagedObject, IViewModel
{
    public virtual void OnPause()
    {
    }

    public virtual void OnResume()
    {
    }
}
