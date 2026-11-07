using System;
using System.Collections.Generic;

namespace FragmentManager.Abstractions
{
  /// <summary>Creates and caches fragments (view models bound to a key).</summary>
  public interface IFragmentService : IDisposable
  {
    /// <summary>
    /// Read-only view of the fragment cache. The returned instance raises
    /// <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>, so it can be bound in XAML.
    /// Mutate the cache only through the methods below.
    /// </summary>
    IReadOnlyDictionary<string, IFragment> Fragments { get; }

    /// <summary>Resolves a new <typeparamref name="T"/> and stores it under <paramref name="key"/>.</summary>
    T CreateFragment<T>(string key) where T : IFragment;

    /// <summary>Resolves a new instance of <paramref name="type"/> and stores it under <paramref name="key"/>.</summary>
    object CreateFragment(string key, Type type);

    /// <summary>Stores an existing fragment under <paramref name="key"/>, destroying the previous one.</summary>
    void SetFragment<T>(string key, T existingFragment) where T : IFragment;

    /// <summary>Destroys the fragment stored under <paramref name="key"/> and removes it from the cache.</summary>
    void RemoveFragment(string key);
  }
}
