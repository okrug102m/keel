

namespace Keel.Models.Fragments;

/// <summary>
/// Base class for fragments cached by <see cref="Keel.Abstractions.Models.ITypedFragments"/> or <see cref="Keel.Abstractions.Views.IFragmentSlots"/>.
/// </summary>
public abstract class Fragment : ManagedObject, IFragment
{
    /// <summary>
    /// Called when the screen that owns this fragment is covered by another one.
    /// </summary>
    public virtual void OnPause()
    {
    }

    /// <summary>
    /// Called when the screen that owns this fragment comes back.
    /// </summary>
    public virtual void OnResume()
    {
    }
}
