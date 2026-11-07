using FragmentManager.Abstractions;

namespace FragmentManager.Models
{
  /// <summary>Base class for fragments managed by <see cref="IFragmentService"/>.</summary>
  public abstract class Fragment : BindableBase, IFragment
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
