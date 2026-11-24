using System.Collections.Specialized;
using System.ComponentModel;


namespace Keel.Models.Common;

/// <summary>
/// Subscriptions of one object to the members it depends on. A change of a source raises the dependent members
/// declared with <c>[DependsOn]</c>, and the guard turns a cycle into one notification per member.
/// </summary>
/// <remarks>
/// A source is observed through every channel it offers: <see cref="INotifyPropertyChanged"/> for a plain
/// object, <see cref="INotifyCollectionChanged"/> for the content of a collection and
/// <see cref="Keel.Abstractions.Models.IItemChangeSource"/> for the state of the items that collection holds. One subscription per
/// source name, so two members depending on the same source are both raised once, not twice.
/// </remarks>
internal sealed class DependentSources
{
    private readonly BindableBase _owner;
    private readonly Dictionary<string, SourceSubscription> _subscriptions = new(StringComparer.Ordinal);
    private readonly HashSet<string> _notified = new(StringComparer.Ordinal);
    private int _depth;

    public DependentSources(BindableBase owner) => _owner = owner;

    /// <summary>
    /// Subscribes to <paramref name="source"/>; a source that raises nothing is skipped, and a name that is
    /// already observed is left as it is.
    /// </summary>
    public void Add(string sourceName, object? source)
    {
        if (source is not INotifyCollectionChanged and not INotifyPropertyChanged and not IItemChangeSource)
        {
            return;
        }

        _ = _subscriptions.TryAdd(sourceName, new SourceSubscription(this, sourceName, source));
    }

    /// <summary>
    /// Releases every subscription; the object may be attached again later.
    /// </summary>
    public void Release()
    {
        foreach (var subscription in _subscriptions.Values)
        {
            subscription.Detach();
        }

        _subscriptions.Clear();
    }

    /// <summary>
    /// Registers that the dependent member is about to be notified and reports whether this is the first time
    /// in the current change.
    /// </summary>
    public bool Mark(string memberName) => _notified.Add(memberName);

    /// <summary>
    /// Raises the dependent members of the changed source; a cycle is walked once.
    /// </summary>
    public void Notify(string? sourceName)
    {
        if (_depth == 0)
        {
            _notified.Clear();

            // The source is already notified: this guards against the pair "A depends on B, B depends on A".
            if (!string.IsNullOrEmpty(sourceName))
            {
                _notified.Add(sourceName);
            }
        }

        _depth++;

        try
        {
            _owner.RaiseDependentNotificationsCore(sourceName);
        }
        finally
        {
            _depth--;
        }
    }

    /// <summary>
    /// One subscription to a nested source: it holds the helper weakly, so a screen that forgot to release its
    /// subscriptions is still collected.
    /// </summary>
    private sealed class SourceSubscription
    {
        private readonly WeakReference<DependentSources> _owner;
        private readonly string _sourceName;
        private readonly object _source;

        public SourceSubscription(DependentSources owner, string sourceName, object source)
        {
            _owner = new WeakReference<DependentSources>(owner);
            _sourceName = sourceName;
            _source = source;

            // A collection reports its composition through CollectionChanged, and Count/Item[] follow from it:
            // subscribing to both channels would give two or three notifications per operation.
            if (source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += OnSourceChanged;
            }
            else if (source is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged += OnSourcePropertyChanged;
            }

            if (source is IItemChangeSource items)
            {
                items.ItemChanged += OnItemsChanged;
            }
        }

        public void Detach()
        {
            if (_source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= OnSourceChanged;
            }
            else if (_source is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= OnSourcePropertyChanged;
            }

            if (_source is IItemChangeSource items)
            {
                items.ItemChanged -= OnItemsChanged;
            }
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void OnItemsChanged(object? sender, EventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void Forward()
        {
            if (_owner.TryGetTarget(out var owner))
            {
                owner.Notify(_sourceName);
                return;
            }

            Detach();
        }
    }
}
