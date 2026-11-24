namespace Keel.Abstractions.Models;

/// <summary>
/// Fragments identified by their type: one instance per type per scope, created on first access.
/// </summary>
public interface ITypedFragments
{
    /// <summary>
    /// Returns the fragment cached for <paramref name="fragmentType"/>, resolving it on first access.
    /// </summary>
    IFragment GetOrCreate(Type fragmentType);

    /// <summary>
    /// Returns the fragment cached for <typeparamref name="T"/>, resolving it on first access.
    /// </summary>
    T GetOrCreate<T>() where T : IFragment;

    /// <summary>
    /// Returns the cached fragment of <typeparamref name="T"/> and throws when there is none.
    /// </summary>
    T Require<T>() where T : IFragment;

    /// <summary>
    /// Returns <c>false</c> when no fragment of <typeparamref name="T"/> has been created yet.
    /// </summary>
    bool TryGet<T>(out T? fragment) where T : IFragment;

    /// <summary>
    /// Destroys the fragment of <paramref name="fragmentType"/> and forgets it.
    /// </summary>
    bool Remove(Type fragmentType);

    /// <summary>
    /// Destroys the fragment of <typeparamref name="T"/> and forgets it.
    /// </summary>
    bool Remove<T>() where T : IFragment;
}
