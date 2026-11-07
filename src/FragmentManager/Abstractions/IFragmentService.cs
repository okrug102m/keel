using System;
using FragmentManager.Models;

namespace FragmentManager.Abstractions
{
  /// <summary>Creates and caches fragments (view models bound to a key).</summary>
  public interface IFragmentService : IDisposable
  {
    /// <summary>Cache of fragments by key. Changes are observable.</summary>
    ObservableDictionary<string, IFragment> Fragments { get; }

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
