using FragmentManager.Abstractions;
using Shuriken;

namespace FragmentManager.Shuriken
{
  /// <summary>Shuriken-based screen base class.</summary>
  public abstract class ObservableViewModel : ObservableObject, IViewModel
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
