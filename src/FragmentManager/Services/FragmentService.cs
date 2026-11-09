using System;
using System.Collections.Generic;
using System.Linq;
using FragmentManager.Abstractions;
using FragmentManager.Models;
using Microsoft.Extensions.DependencyInjection;

namespace FragmentManager.Services
{
  /// <inheritdoc />
  public class FragmentService : IFragmentService
  {
    private readonly IServiceProvider provider;
    private readonly ObservableDictionary<string, IFragment> fragments =
      new ObservableDictionary<string, IFragment>();
    private bool disposed;

    public FragmentService(IServiceProvider provider)
    {
      this.provider = provider ?? throw new ArgumentNullException(nameof(provider));
    }

    public IReadOnlyDictionary<string, IFragment> Fragments => fragments;

    public T CreateFragment<T>(string key) where T : IFragment
    {
      return (T)CreateFragment(key, typeof(T));
    }

    public object CreateFragment(string key, Type type)
    {
      if (type == null)
        throw new ArgumentNullException(nameof(type));
      if (!typeof(IFragment).IsAssignableFrom(type))
        throw new ArgumentException($"Type '{type}' does not implement {nameof(IFragment)}.", nameof(type));
      ThrowIfDisposed();

      var fragment = provider.GetService(type) as IFragment
        ?? throw new InvalidOperationException($"The resolved instance of '{type}' is not an {nameof(IFragment)}.");

      SetFragment(key, fragment);
      return fragment;
    }

    public void SetFragment<T>(string key, T existingFragment) where T : IFragment
    {
      if (key == null)
        throw new ArgumentNullException(nameof(key));
      if (existingFragment == null)
        throw new ArgumentNullException(nameof(existingFragment));
      ThrowIfDisposed();

      if (fragments.TryGetValue(key, out var previous))
      {
        if (ReferenceEquals(previous, existingFragment))
          return;

        fragments[key] = existingFragment;
        previous.OnDestroy();
      }
      else
      {
        fragments.Add(key, existingFragment);
      }

      existingFragment.OnCreated();
    }

    public void RemoveFragment(string key)
    {
      if (key == null)
        throw new ArgumentNullException(nameof(key));
      if (!fragments.TryGetValue(key, out var fragment))
        return;

      fragments.Remove(key);
      fragment.OnDestroy();
    }

    public void Dispose()
    {
      if (disposed)
        return;

      disposed = true;
      foreach (var fragment in fragments.Values.ToArray())
        fragment.OnDestroy();

      fragments.Clear();
    }

    private void ThrowIfDisposed()
    {
      if (disposed)
        throw new ObjectDisposedException(nameof(FragmentService));
    }
  }
}
