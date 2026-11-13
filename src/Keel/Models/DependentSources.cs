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
    /// Subscribes to <paramref name="source"/>; a source that raises nothing is skipped.
    /// </summary>
    public void Add(string sourceName, object? source)
    {
        if (source is not INotifyCollectionChanged && source is not INotifyPropertyChanged)
        {
            return;
        }

        _subscriptions.Add(new SourceSubscription(this, sourceName, source));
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

        public SourceSubscription(DependentSources owner, string sourceName, object source)
        {
            _owner = new WeakReference<DependentSources>(owner);
            _sourceName = sourceName;
            _source = source;

            if (source is INotifyCollectionChanged collection)
            {
                collection.CollectionChanged += OnCollectionChanged;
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
        }

        private void OnSourcePropertyChanged(object? sender, PropertyChangedEventArgs args)
        {
            _ = sender;
            _ = args;

            Forward();
        }

        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs args)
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
