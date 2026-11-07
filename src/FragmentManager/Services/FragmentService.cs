using System;
using System.Linq;
using Autofac;
using FragmentManager.Abstractions;
using FragmentManager.Models;

namespace FragmentManager.Services
{
  /// <inheritdoc />
  public class FragmentService : IFragmentService
  {
    private readonly ILifetimeScope scope;
    private bool disposed;

    public FragmentService(ILifetimeScope scope)
    {
      this.scope = scope ?? throw new ArgumentNullException(nameof(scope));
    }

    public ObservableDictionary<string, IFragment> Fragments { get; } =
      new ObservableDictionary<string, IFragment>();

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

      var fragment = scope.Resolve(type) as IFragment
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

      if (Fragments.TryGetValue(key, out var previous))
      {
        if (ReferenceEquals(previous, existingFragment))
          return;

        Fragments[key] = existingFragment;
        previous.OnDestroy();
      }
      else
      {
        Fragments.Add(key, existingFragment);
      }

      existingFragment.OnCreated();
    }

    public void RemoveFragment(string key)
    {
      if (key == null)
        throw new ArgumentNullException(nameof(key));
      if (!Fragments.TryGetValue(key, out var fragment))
        return;

      Fragments.Remove(key);
      fragment.OnDestroy();
    }

    public void Dispose()
    {
      if (disposed)
        return;

      disposed = true;
      foreach (var fragment in Fragments.Values.ToArray())
        fragment.OnDestroy();

      Fragments.Clear();
    }

    private void ThrowIfDisposed()
    {
      if (disposed)
        throw new ObjectDisposedException(nameof(FragmentService));
    }
  }
}
