using System.Runtime.CompilerServices;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <inheritdoc />
public sealed class FragmentService : IFragmentService
{
    private readonly IServiceProvider provider;
    private readonly Dictionary<Type, IFragment> byType = new();
    private readonly Dictionary<string, IFragment> byKey = new(StringComparer.Ordinal);
    private readonly List<string> keyOrder = new();
    private readonly List<IFragment> ordered = new();
    private readonly Dictionary<IFragment, object> owners = new(ReferenceComparer.Instance);
    private bool disposed;

    public FragmentService(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        this.provider = provider;
    }

    public event EventHandler<FragmentKeyChangedEventArgs>? KeyChanged;

    public IReadOnlyCollection<IFragment> Fragments => ordered;

    public IReadOnlyCollection<string> Keys => keyOrder;

    public IFragment GetOrCreate(Type fragmentType)
    {
        ArgumentNullException.ThrowIfNull(fragmentType);
        EnsureFragmentType(fragmentType);
        ThrowIfDisposed();

        if (byType.TryGetValue(fragmentType, out var cached))
        {
            return cached;
        }

        var fragment = Resolve(fragmentType, []);
        Adopt(fragment, fragmentType);
        byType.Add(fragmentType, fragment);

        return fragment;
    }

    public T GetOrCreate<T>() where T : IFragment
    {
        return (T)GetOrCreate(typeof(T));
    }

    public T Require<T>() where T : IFragment
    {
        ThrowIfDisposed();

        return byType.TryGetValue(typeof(T), out var fragment)
          ? (T)fragment
          : throw new KeyNotFoundException($"Fragment '{typeof(T)}' has not been created yet. Use {nameof(GetOrCreate)}<T>().");
    }

    public bool TryGet<T>(out T? fragment) where T : IFragment
    {
        ThrowIfDisposed();

        if (byType.TryGetValue(typeof(T), out var cached))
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

        if (!byType.Remove(fragmentType, out var fragment))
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

        return byKey.TryGetValue(slot, out var fragment) ? fragment : null;
    }

    public T Require<T>(string key) where T : IFragment
    {
        return Find(key) is T fragment
          ? fragment
          : throw new KeyNotFoundException($"Fragment '{typeof(T)}' is not cached under key '{key}'.");
    }

    public bool TryGet<T>(string key, out T? fragment) where T : IFragment
    {
        fragment = Find(key) is T cached ? cached : default;
        return fragment != null;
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

        if (fragment == null)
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

        if (!byKey.Remove(slot, out var fragment))
        {
            return false;
        }

        keyOrder.Remove(slot);
        Release(fragment);
        KeyChanged?.Invoke(this, new FragmentKeyChangedEventArgs(slot, null));

        return true;
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (disposed)
        {
            return;
        }

        disposed = true;

        for (var index = ordered.Count - 1; index >= 0; index--)
        {
            ordered[index].OnDestroy();
        }

        ordered.Clear();
        owners.Clear();
        byType.Clear();
        byKey.Clear();
        keyOrder.Clear();
    }

    private void SetSlot(string key, IFragment fragment)
    {
        if (byKey.TryGetValue(key, out var previous) && ReferenceEquals(previous, fragment))
        {
            return;
        }

        // Проверяем до изменения состояния: иначе занятый инстанс уже попал бы в слот.
        EnsureNotOwned(fragment);

        if (previous != null)
        {
            Release(previous);
        }
        else
        {
            keyOrder.Add(key);
        }

        byKey[key] = fragment;
        Adopt(fragment, key);
        KeyChanged?.Invoke(this, new FragmentKeyChangedEventArgs(key, fragment));
    }

    private void EnsureNotOwned(IFragment fragment)
    {
        if (owners.TryGetValue(fragment, out var owner))
        {
            throw new InvalidOperationException(
              $"Fragment '{fragment.GetType()}' is already cached as '{owner}'. An instance can live in one place only; create a new one instead.");
        }
    }

    /// <summary>Takes ownership: the fragment gets the scope and <see cref="IInternalManagedObject.OnCreated"/>.</summary>
    private void Adopt(IFragment fragment, object owner)
    {
        EnsureNotOwned(fragment);

        if (fragment is IServiceProviderHost host)
        {
            host.AttachServices(provider);
        }

        owners.Add(fragment, owner);
        ordered.Add(fragment);
        fragment.OnCreated();
    }

    private void Release(IFragment fragment)
    {
        owners.Remove(fragment);
        ordered.Remove(fragment);
        fragment.OnDestroy();
    }

    private IFragment Resolve(Type type, object?[] arguments)
    {
        var instance = arguments.Length == 0 ? provider.GetService(type) : null;
        instance ??= ActivatorUtilities.CreateInstance(provider, type, arguments!);

        return instance as IFragment
          ?? throw new InvalidOperationException($"The resolved instance of '{type}' is not an {nameof(IFragment)}.");
    }

    private static void EnsureFragmentType(Type type)
    {
        if (!typeof(IFragment).IsAssignableFrom(type))
        {
            throw new ArgumentException($"Type '{type}' does not implement {nameof(IFragment)}.", nameof(type));
        }
    }

    private static string EnsureKey(string key)
    {
        return string.IsNullOrWhiteSpace(key)
          ? throw new ArgumentException("A fragment key must not be empty.", nameof(key))
          : key;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(disposed, this);
    }

    /// <summary>Instances are compared by reference: a view model may override <c>Equals</c>.</summary>
    private sealed class ReferenceComparer : IEqualityComparer<IFragment>
    {
        public static readonly ReferenceComparer Instance = new();

        public bool Equals(IFragment? left, IFragment? right) => ReferenceEquals(left, right);

        public int GetHashCode(IFragment fragment) => RuntimeHelpers.GetHashCode(fragment);
    }
}
