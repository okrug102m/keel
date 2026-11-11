using Keel.Abstractions;

namespace Keel.Services;

/// <inheritdoc />
public sealed class FragmentService : IFragmentService
{
    private readonly IServiceProvider provider;
    private readonly Dictionary<Type, IFragment> byType = new();
    private readonly List<IFragment> ordered = new();
    private bool disposed;

    public FragmentService(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        this.provider = provider;
    }

    public IReadOnlyCollection<IFragment> Fragments => ordered;

    public IFragment GetOrCreate(Type fragmentType)
    {
        ArgumentNullException.ThrowIfNull(fragmentType);

        if (!typeof(IFragment).IsAssignableFrom(fragmentType))
        {
            throw new ArgumentException($"Type '{fragmentType}' does not implement {nameof(IFragment)}.", nameof(fragmentType));
        }

        ObjectDisposedException.ThrowIf(disposed, this);

        if (byType.TryGetValue(fragmentType, out var cached))
        {
            return cached;
        }

        if (provider.GetService(fragmentType) is not IFragment fragment)
        {
            throw new InvalidOperationException(
                $"'{fragmentType}' is not registered. Add it to the scanned assembly or register it with services.AddScoped<{fragmentType.Name}>().");
        }

        if (fragment is IServiceProviderHost host)
        {
            host.AttachServices(provider);
        }

        byType.Add(fragmentType, fragment);
        ordered.Add(fragment);
        fragment.OnCreated();

        return fragment;
    }

    public T GetOrCreate<T>() where T : IFragment
    {
        return (T)GetOrCreate(typeof(T));
    }

    public T Require<T>() where T : IFragment
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        return byType.TryGetValue(typeof(T), out var fragment)
            ? (T)fragment
            : throw new KeyNotFoundException($"Fragment '{typeof(T)}' has not been created yet. Use {nameof(GetOrCreate)}<T>().");
    }

    public bool TryGet<T>(out T? fragment) where T : IFragment
    {
        ObjectDisposedException.ThrowIf(disposed, this);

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

        ObjectDisposedException.ThrowIf(disposed, this);

        if (!byType.Remove(fragmentType, out var fragment))
        {
            return false;
        }

        ordered.Remove(fragment);
        fragment.OnDestroy();
        return true;
    }

    public bool Remove<T>() where T : IFragment
    {
        return Remove(typeof(T));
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
        byType.Clear();
    }
}
