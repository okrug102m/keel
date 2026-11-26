namespace Keel.Services.Navigation;

/// <summary>
/// Screens kept alive by a stack: one screen per view model type, so returning to the type restores the same
/// instance with its state.
/// </summary>
/// <remarks>
/// The cache stores nothing but the screens: it does not decide when they are paused or destroyed, and it does
/// not know which one is current — that is the history. Every change happens under the gate it shares with
/// <see cref="NavigationStack"/>.
/// </remarks>
internal sealed class NavigationCache
{
    private readonly Dictionary<Type, NavigationElement> _elements = [];
    private readonly Lock _gate;

    public NavigationCache(Lock gate)
    {
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _elements.Count;
            }
        }
    }

    /// <summary>Cached screens in the order they were added.</summary>
    public NavigationElement[] Snapshot()
    {
        lock (_gate)
        {
            return [.. _elements.Values];
        }
    }

    public NavigationElement? Find(Type viewModelType)
    {
        lock (_gate)
        {
            return _elements.TryGetValue(viewModelType, out var element) ? element : null;
        }
    }

    public void Add(Type viewModelType, NavigationElement element)
    {
        lock (_gate)
        {
            _elements.Add(viewModelType, element);
        }
    }

    /// <summary>Forgets the cached screen of <paramref name="viewModelType"/> without touching its lifetime.</summary>
    public NavigationElement? Remove(Type viewModelType)
    {
        lock (_gate)
        {
            return _elements.Remove(viewModelType, out var element) ? element : null;
        }
    }

    /// <summary>Forgets every cached screen and returns them; their lifetime is not touched.</summary>
    public NavigationElement[] DetachAll()
    {
        lock (_gate)
        {
            var elements = Snapshot();
            _elements.Clear();

            return elements;
        }
    }
}
