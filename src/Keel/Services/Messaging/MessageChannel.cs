namespace Keel.Services.Messaging;

/// <summary>
/// The channel of one message type: the subscriptions themselves and a ready array for publishing,
/// rebuilt only when a handler is added or removed, not for every message.
/// </summary>
internal sealed class MessageChannel<T>
{
    private readonly List<Subscription<T>> _items = [];

    private Subscription<T>[] _snapshot = [];

    public int Count => _items.Count;

    public bool HasAsync { get; private set; }

    public bool HasDispatch { get; private set; }

    public Subscription<T>[] Snapshot => _snapshot;

    public void Add(Subscription<T> subscription)
    {
        _items.Add(subscription);
        Rebuild();
    }

    public void Remove(Subscription<T> subscription)
    {
        if (_items.Remove(subscription))
        {
            Rebuild();
        }
    }

    public void RemoveRange(List<Subscription<T>> subscriptions)
    {
        foreach (var subscription in subscriptions)
        {
            _items.Remove(subscription);
        }

        Rebuild();
    }

    public void RemoveHandler(Delegate handler)
    {
        if (_items.RemoveAll(subscription => subscription.Matches(handler)) > 0)
        {
            Rebuild();
        }
    }

    private void Rebuild()
    {
        _snapshot = _items.Count == 0 ? [] : _items.ToArray();

        var hasAsync = false;
        var hasDispatch = false;

        foreach (var subscription in _items)
        {
            hasAsync |= subscription.Async;
            hasDispatch |= subscription.DispatchToUi;
        }

        HasAsync = hasAsync;
        HasDispatch = hasDispatch;
    }
}
