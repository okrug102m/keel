using Keel.Abstractions;

namespace Keel.Models;

/// <summary>
/// Base class for fragments cached by <see cref="IFragmentService"/>.
/// </summary>
public abstract class Fragment : ManagedObject, IFragment
{
    public virtual void OnPause()
    {
    }

    public virtual void OnResume()
    {
    }
}
