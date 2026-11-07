using FragmentManager.Abstractions;
using FragmentManager.Models;

namespace FragmentManager.ViewModels
{
  /// <summary>Base class for screens managed by <see cref="INavigationService"/>.</summary>
  public abstract class ViewModel : BindableBase, IViewModel
  {
    public virtual void OnCreated()
    {
    }

    public virtual void OnPause()
    {
    }

    public virtual void OnResume()
    {
    }

    public virtual void OnDestroy()
    {
    }
  }
}
