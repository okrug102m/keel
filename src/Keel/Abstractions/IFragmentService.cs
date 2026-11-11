namespace Keel.Abstractions;

/// <summary>
/// Caches fragments — view models of reusable parts — by their type. A fragment is identified by its
/// type, so there are no string keys: two instances of the same part means two classes.
/// </summary>
public interface IFragmentService : IDisposable
{
    /// <summary>Cached fragments in creation order.</summary>
    IReadOnlyCollection<IFragment> Fragments { get; }

    /// <summary>Returns the cached fragment, resolving and caching it on first access.</summary>
    IFragment GetOrCreate(Type fragmentType);

    /// <summary>Returns the cached fragment, resolving and caching it on first access.</summary>
    T GetOrCreate<T>() where T : IFragment;

    /// <summary>Returns the cached fragment and throws when it has not been created yet.</summary>
    T Require<T>() where T : IFragment;

    /// <summary>Returns <c>false</c> when the fragment has not been created yet.</summary>
    bool TryGet<T>(out T? fragment) where T : IFragment;

    /// <summary>Destroys the fragment and forgets it, so the next access creates a fresh one.</summary>
    bool Remove(Type fragmentType);

    /// <summary>Destroys the fragment and forgets it, so the next access creates a fresh one.</summary>
    bool Remove<T>() where T : IFragment;
}
