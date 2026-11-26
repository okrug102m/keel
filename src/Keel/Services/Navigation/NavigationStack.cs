namespace Keel.Services.Navigation;

/// <summary>
/// History of one navigation stack: the screens in the order they were opened, with the current screen last.
/// </summary>
/// <remarks>
/// The stack stores nothing but the history: no lifecycle, no cache, no dispatcher. Every change happens under
/// the gate it shares with <see cref="NavigationCache"/>, so a cache removal from another thread cannot split a
/// history change. The gate is reentrant, which lets <see cref="NavigationService"/> hold it across several
/// calls of the stack and the cache.
/// </remarks>
internal sealed class NavigationStack
{
    private readonly List<NavigationElement> _elements = [];
    private readonly Lock _gate;

    public NavigationStack(Lock gate)
    {
        _gate = gate ?? throw new ArgumentNullException(nameof(gate));
    }

    /// <summary>True when there is a screen below the current one.</summary>
    public bool CanGoBack => Count > 1;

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

    /// <summary>Screen shown now; <c>null</c> when the history is empty.</summary>
    public NavigationElement? Current
    {
        get
        {
            lock (_gate)
            {
                return _elements.Count == 0 ? null : _elements[^1];
            }
        }
    }

    public void Push(NavigationElement element)
    {
        lock (_gate)
        {
            _elements.Add(element);
        }
    }

    /// <summary>Takes the current screen off the history; <c>null</c> when there is none.</summary>
    public NavigationElement? Pop()
    {
        lock (_gate)
        {
            if (_elements.Count == 0)
            {
                return null;
            }

            var element = _elements[^1];
            _elements.RemoveAt(_elements.Count - 1);

            return element;
        }
    }

    /// <summary>
    /// Takes <paramref name="element"/> off the history when it is the current screen, so a caller cannot
    /// detach a screen another thread has just removed or replaced.
    /// </summary>
    /// <returns><c>true</c> when the screen was the current one and left the history.</returns>
    public bool TryPop(NavigationElement element)
    {
        lock (_gate)
        {
            if (_elements.Count == 0 || !ReferenceEquals(_elements[^1], element))
            {
                return false;
            }

            _elements.RemoveAt(_elements.Count - 1);

            return true;
        }
    }

    /// <summary>Removes the screen wherever it is in the history.</summary>
    /// <returns><c>true</c> when the history contained it.</returns>
    public bool Remove(NavigationElement element)
    {
        lock (_gate)
        {
            return _elements.Remove(element);
        }
    }

    public int IndexOf(NavigationElement element)
    {
        lock (_gate)
        {
            return _elements.IndexOf(element);
        }
    }

    public bool Contains(NavigationElement element)
    {
        lock (_gate)
        {
            return _elements.Contains(element);
        }
    }

    /// <summary>Copy of the history, bottom first; changing it does not change the stack.</summary>
    public List<NavigationElement> Snapshot()
    {
        lock (_gate)
        {
            return [.. _elements];
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _elements.Clear();
        }
    }
}
