using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Keel.Services.Fragments;

/// <summary>
/// Caches fragments by type and by key in one scope; the instance lives until the scope or the
/// service is disposed.
/// </summary>
public sealed class FragmentService : IFragmentService, ITypedFragments, IFragmentSlots, IFragmentStore
{
    private readonly IServiceProvider _provider;
    private readonly ITypeFactory _factory;
    private readonly Dictionary<Type, IFragment> _byType = new();
    private readonly ObservableDictionary<string, IFragment> _byKey = new(StringComparer.Ordinal);
    private readonly List<IFragment> _ordered = new();
    private readonly Dictionary<IFragment, object> _owners = new(ReferenceComparer.Instance);
    private bool _disposed;
    private bool _paused;

    public FragmentService(IServiceProvider provider)
      : this(provider, TypeFactory.Instance)
    {
    }

    /// <summary>
    /// Creates the cache over a container and the factory that builds a fragment type known at run time.
    /// </summary>
    /// <param name="provider">Scope the fragments and their dependencies come from.</param>
    /// <param name="factory">Factory for an unregistered fragment type.</param>
    public FragmentService(IServiceProvider provider, ITypeFactory factory)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(factory);
        _provider = provider;
        _factory = factory;
    }

    public ITypedFragments TypeFragment => this;

    public IFragmentSlots KeyFragment => this;

    public IReadOnlyDictionary<string, IFragment> Fragments => _byKey;

    public IReadOnlyCollection<IFragment> Instances => _ordered;

    public IFragment GetOrCreate(Type fragmentType)
    {
        ArgumentNullException.ThrowIfNull(fragmentType);
        EnsureFragmentType(fragmentType);
        ThrowIfDisposed();

        if (_byType.TryGetValue(fragmentType, out var cached))
        {
            return cached;
        }

        var fragment = Resolve(fragmentType, []);
        Adopt(fragment, fragmentType);
        _byType.Add(fragmentType, fragment);

        return fragment;
    }

    public T GetOrCreate<T>() where T : IFragment
    {
        return (T)GetOrCreate(typeof(T));
    }

    public T Require<T>() where T : IFragment
    {
        ThrowIfDisposed();

        return _byType.TryGetValue(typeof(T), out var fragment)
          ? (T)fragment
          : throw new KeyNotFoundException(
            string.Format(
              CultureInfo.InvariantCulture, ErrorMessages.FragmentNotCreated, typeof(T), nameof(GetOrCreate)));
    }

    public bool TryGet<T>(out T? fragment) where T : IFragment
    {
        ThrowIfDisposed();

        if (_byType.TryGetValue(typeof(T), out var cached))
        {
            fragment = (T)cached;
            return true;
        }

        fragment = default;
        return false;
    }

    public bool Remove(Type fragmentType)
    {
        ArgumentNullException.ThrowIfNull(fragmentType);
        ThrowIfDisposed();

        if (!_byType.Remove(fragmentType, out var fragment))
        {
            return false;
        }

        Release(fragment);
        return true;
    }

    public bool Remove<T>() where T : IFragment
    {
        return Remove(typeof(T));
    }

    public IFragment? Find(string key)
    {
        var slot = EnsureKey(key);
        ThrowIfDisposed();

        return _byKey.TryGetValue(slot, out var fragment) ? fragment : null;
    }

    public T Require<T>(string key) where T : IFragment
    {
        return Find(key) is T fragment
          ? fragment
          : throw new KeyNotFoundException(
            string.Format(CultureInfo.InvariantCulture, ErrorMessages.FragmentNotCached, typeof(T), key));
    }

    public bool TryGet<T>(string key, out T? fragment) where T : IFragment
    {
        fragment = Find(key) is T cached ? cached : default;
        return fragment is not null;
    }

    public T CreateFragment<T>(string key, params object?[] arguments) where T : IFragment
    {
        return (T)CreateFragment(key, typeof(T), arguments);
    }

    public object CreateFragment(string key, Type type, params object?[] arguments)
    {
        ArgumentNullException.ThrowIfNull(type);
        EnsureFragmentType(type);

        var slot = EnsureKey(key);
        ThrowIfDisposed();

        var fragment = Resolve(type, arguments);
        SetSlot(slot, fragment);

        return fragment;
    }

    public void SetFragment(string key, IFragment? fragment)
    {
        var slot = EnsureKey(key);
        ThrowIfDisposed();

        if (fragment is null)
        {
            RemoveFragment(slot);
            return;
        }

        SetSlot(slot, fragment);
    }

    public bool RemoveFragment(string key)
    {
        var slot = EnsureKey(key);
        ThrowIfDisposed();

        if (!_byKey.TryGetValue(slot, out var fragment))
        {
            return false;
        }

        // The key goes first: the control bound to the slot must not see a destroyed fragment,
        // even when OnDestroy throws.
        _byKey.Remove(slot);
        Release(fragment);

        return true;
    }

    public void PauseAll()
    {
        ThrowIfDisposed();

        if (_paused)
        {
            return;
        }

        _paused = true;

        for (var index = _ordered.Count - 1; index >= 0; index--)
        {
            _ordered[index].OnPause();
        }
    }

    public void ResumeAll()
    {
        ThrowIfDisposed();

        if (!_paused)
        {
            return;
        }

        _paused = false;

        for (var index = 0; index < _ordered.Count; index++)
        {
            _ordered[index].OnResume();
        }
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (_disposed)
        {
            return;
        }

        _disposed = true;

        for (var index = _ordered.Count - 1; index >= 0; index--)
        {
            try
            {
                _ordered[index].OnDestroy();
            }
            catch
            {
                // One broken fragment must not stop the scope cleanup.
            }
        }

        _ordered.Clear();
        _owners.Clear();
        _byType.Clear();

        // The scope may be disposed from a background thread: a collection notification here would reach a
        // control on the UI thread and make it touch Avalonia from the wrong one.
        _byKey.ClearSilently();
    }

    private void SetSlot(string key, IFragment fragment)
    {
        if (_byKey.TryGetValue(key, out var previous) && ReferenceEquals(previous, fragment))
        {
            return;
        }

        // Checked before any mutation: otherwise an owned instance would already sit in the slot.
        EnsureNotOwned(fragment);

        if (previous is not null)
        {
            Release(previous);
        }

        _byKey[key] = fragment;

        try
        {
            Adopt(fragment, key);
        }
        catch
        {
            // Do not leave a fragment whose OnCreated failed in the slot.
            _byKey.Remove(key);
            throw;
        }
    }

    private void EnsureNotOwned(IFragment fragment)
    {
        if (_owners.TryGetValue(fragment, out var owner))
        {
            throw new InvalidOperationException(
              $"Fragment '{fragment.GetType()}' is already cached as '{owner}'. "
              + "An instance can live in one place only; create a new one instead.");
        }
    }

    /// <summary>
    /// Takes ownership: the fragment gets the scope and <see cref="Keel.Abstractions.Models.IManagedObject.OnCreated"/>.
    /// </summary>
    private void Adopt(IFragment fragment, object owner)
    {
        EnsureNotOwned(fragment);

        if (fragment is IServiceProviderHost host)
        {
            host.AttachServices(_provider);
        }

        _owners.Add(fragment, owner);
        _ordered.Add(fragment);

        try
        {
            fragment.OnCreated();

            if (_paused)
            {
                fragment.OnPause();
            }
        }
        catch
        {
            // A fragment whose OnCreated failed is not cached: leave no half-owned instance behind.
            _owners.Remove(fragment);
            _ordered.Remove(fragment);
            throw;
        }
    }

    private void Release(IFragment fragment)
    {
        _owners.Remove(fragment);
        _ordered.Remove(fragment);
        fragment.OnDestroy();
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2067",
      Justification = "Fragments are created from the type recorded by CreateFragment; a trimmed app roots its fragments explicitly.")]
    private IFragment Resolve(Type type, object?[] arguments)
    {
        var instance = arguments.Length == 0 ? _provider.GetService(type) : null;
        instance ??= _factory.Create(type, _provider, arguments);

        return instance as IFragment
          ?? throw new InvalidOperationException(
            string.Format(CultureInfo.InvariantCulture, ErrorMessages.NotAFragment, type, nameof(IFragment)));
    }

    private static void EnsureFragmentType(Type type)
    {
        if (!typeof(IFragment).IsAssignableFrom(type))
        {
            throw new ArgumentException(
              string.Format(
                CultureInfo.InvariantCulture, ErrorMessages.NotAFragmentType, type, nameof(IFragment)),
              nameof(type));
        }
    }

    private static string EnsureKey(string key)
    {
        return string.IsNullOrWhiteSpace(key)
          ? throw new ArgumentException(ErrorMessages.FragmentKeyEmpty, nameof(key))
          : key;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }

    /// <summary>
    /// Instances are compared by reference: a view model may override <c>Equals</c>.
    /// </summary>
    private sealed class ReferenceComparer : IEqualityComparer<IFragment>
    {
        public static readonly ReferenceComparer Instance = new();

        public bool Equals(IFragment? left, IFragment? right) => ReferenceEquals(left, right);

        public int GetHashCode(IFragment fragment) => RuntimeHelpers.GetHashCode(fragment);
    }
}
