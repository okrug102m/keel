namespace Keel.Abstractions;

/// <summary>
/// Caches fragments — view models of reusable parts — in two independent ways:
/// by type (one instance per type per scope) and by key (a named slot that any code can fill and
/// replace). An instance lives in exactly one of the two stores, so <see cref="IDisposable.Dispose"/> destroys
/// every fragment once.
/// </summary>
public interface IFragmentService : IDisposable
{
    /// <summary>
    /// Live fragments of both stores, in creation order.
    /// </summary>
    IReadOnlyCollection<IFragment> Fragments { get; }

    /// <summary>
    /// Keys that currently hold a fragment, in creation order.
    /// </summary>
    IReadOnlyCollection<string> Keys { get; }

    /// <summary>
    /// Raised when a key gets new content or is emptied. Only keyed slots use it.
    /// </summary>
    event EventHandler<FragmentKeyChangedEventArgs>? KeyChanged;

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

    /// <summary>
    /// Returns the fragment stored under <paramref name="key"/>, or <c>null</c>.
    /// </summary>
    IFragment? Find(string key);

    /// <summary>
    /// Returns the fragment stored under <paramref name="key"/> and throws when it is missing or of another type.
    /// </summary>
    T Require<T>(string key) where T : IFragment;

    /// <summary>
    /// Returns <c>false</c> when the key is empty or holds another type.
    /// </summary>
    bool TryGet<T>(string key, out T? fragment) where T : IFragment;

    /// <summary>
    /// Resolves a new <typeparamref name="T"/> and stores it under <paramref name="key"/>, destroying
    /// the previous one. <paramref name="arguments"/> go to the constructor, dependencies come from DI.
    /// </summary>
    T CreateFragment<T>(string key, params object?[] arguments) where T : IFragment;

    /// <summary>
    /// Resolves a new instance of <paramref name="type"/> and stores it under <paramref name="key"/>.
    /// </summary>
    object CreateFragment(string key, Type type, params object?[] arguments);

    /// <summary>
    /// Stores an existing fragment under <paramref name="key"/>, destroying the previous one; <c>null</c> empties the key.
    /// </summary>
    void SetFragment(string key, IFragment? fragment);

    /// <summary>
    /// Destroys the fragment stored under <paramref name="key"/> and forgets the key.
    /// </summary>
    bool RemoveFragment(string key);
}
