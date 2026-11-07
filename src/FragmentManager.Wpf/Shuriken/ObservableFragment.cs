using FragmentManager.Abstractions;
using Shuriken;

namespace FragmentManager.Shuriken
{
  /// <summary>Shuriken-based fragment base class.</summary>
  public abstract class ObservableFragment : ObservableObject, IFragment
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
