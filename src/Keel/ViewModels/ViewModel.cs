
namespace Keel.ViewModels;

/// <summary>
/// Base class for screens managed by <see cref="Keel.Abstractions.Services"/>.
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
