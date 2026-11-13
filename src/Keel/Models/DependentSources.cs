using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Keel.Models;

/// <summary>
/// Subscriptions of one object to the members it depends on. A change of a source raises the dependent members
/// declared with <c>[DependsOn]</c>, and the guard turns a cycle into one notification per member.
/// </summary>
/// <remarks>
/// The helper is created lazily by <see cref="BindableBase"/> and lives as long as the object; subscriptions
/// hold it weakly, so a source that outlives the screen does not keep the screen alive.
/// </remarks>
internal sealed class DependentSources
{
    private readonly BindableBase _owner;
    private readonly List<SourceSubscription> _subscriptions = [];
    private readonly HashSet<string> _notified = new(StringComparer.Ordinal);
    private int _depth;

    public DependentSources(BindableBase owner) => _owner = owner;

    /// <summary>
    /// Subscribes to <paramref name="source"/>; a source that raises nothing is skipped. When
    /// <paramref name="watchItems"/> is true, a collection source also reports the changes of the items it
    /// holds, which is what a member computed over the state of the rows needs.
    /// </summary>
    public void Add(string sourceName, object? source, bool watchItems = false)
    {
        if (source is not INotifyCollectionChanged && source is not INotifyPropertyChanged)
        {
            return;
        }

        _subscriptions.Add(new SourceSubscription(this, sourceName, source, watchItems));
    }

    /// <summary>
    /// Releases every subscription; the object may be attached again later.
    /// </summary>
    public void Release()
    {
        foreach (var subscription in _subscriptions)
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

            // Источник уже уведомлён: это защищает от пары «A зависит от B, B зависит от A».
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
        private readonly bool _watchItems;
        private readonly List<INotifyPropertyChanged> _items = [];

        public SourceSubscription(DependentSources owner, string sourceName, object source, bool watchItems)
        {
            _owner = new WeakReference<DependentSources>(owner);
            _sourceName = sourceName;
            _source = source;
            _watchItems = watchItems && source is INotifyCollectionChanged;

            if (source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += OnCollectionChanged;

                if (_watchItems)
                {
                    ObserveItems(collection);
                }

                return;
            }

            ((INotifyPropertyChanged)source).PropertyChanged += OnSourcePropertyChanged;
        }

        public void Detach()
        {
            if (_source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged -= OnCollectionChanged;
            }

            if (_source is INotifyPropertyChanged notifier)
            {
                notifier.PropertyChanged -= OnSourcePropertyChanged;
            }

            DetachItems();
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
        {
            _ = args;

            // Состав коллекции изменился — пересобираем подписки на элементы: так Add, Remove, Move
            // и Reset обрабатываются одинаково, без разбора того, что именно пришло в событии.
            if (_watchItems && sender is INotifyCollectionChanged collection)
            {
                ObserveItems(collection);
            }

            Forward();
        }

        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        /// <summary>
        /// Subscribes to the current items of the collection: a change of an item's own property is what a
        /// member computed over the state of the rows depends on. The collection keeps the items alive, so the
        /// subscription adds no lifetime of its own.
        /// </summary>
        private void ObserveItems(INotifyCollectionChanged collection)
        {
            DetachItems();

            if (collection is not IEnumerable items)
            {
                return;
            }

            foreach (var item in items)
            {
                if (item is INotifyPropertyChanged notifier)
                {
                    notifier.PropertyChanged += OnItemPropertyChanged;
                    _items.Add(notifier);
                }
            }
        }

        private void DetachItems()
        {
            foreach (var item in _items)
            {
                item.PropertyChanged -= OnItemPropertyChanged;
            }

            _items.Clear();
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
