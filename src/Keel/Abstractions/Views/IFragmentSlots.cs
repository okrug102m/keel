namespace Keel.Abstractions.Views;

/// <summary>
/// Fragments identified by a key: a named slot that any code fills and replaces, so one type can be
/// shown in several places with different data.
/// </summary>
public interface IFragmentSlots
{
    /// <summary>
    /// Fragments stored under keys, in insertion order. The returned instance raises
    /// <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>, so XAML binds it as
    /// <c>Content="{Binding Slots.Fragments[Left]}"</c>; a replaced or removed slot updates the bound
    /// control without extra code. Mutate the store only through the methods below.
    /// </summary>
    IReadOnlyDictionary<string, IFragment> Fragments { get; }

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
