using Keel.Abstractions;

namespace Keel.Models;

/// <summary>
/// Base class for fragments cached by <see cref="ITypedFragments"/> or <see cref="IFragmentSlots"/>.
/// </summary>
/// <remarks>
/// A fragment owns disposable state — a debouncer, a timer, a player subscription — and the framework destroys
/// it through <see cref="ManagedObject.OnDestroy"/>. <see cref="IDisposable"/> is the same hook under the name
/// .NET expects, so a fragment that holds such fields is disposable for the analyzers without extra code.
/// </remarks>
public abstract class Fragment : ManagedObject, IFragment, IDisposable
{
    private bool _disposed;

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

    /// <summary>
    /// Destroys the fragment, which is what the framework does when the screen is gone and what the .NET
    /// convention expects from a type that holds disposable fields. A second call does nothing: the container
    /// and the framework may release the same fragment, and both go through this method.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        OnDestroy();
        GC.SuppressFinalize(this);
    }
}
