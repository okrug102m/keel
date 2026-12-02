using System.Collections;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Keel.Collections;

/// <summary>
/// <c>ObservableCollection{T}</c> that can change many items at once and raises a single
/// <see cref="NotifyCollectionChangedAction.Reset"/> instead of one event per item, so a bound
/// <c>ItemsControl</c> rebuilds once.
/// </summary>
/// <remarks>
/// While someone listens to <c>ItemChanged</c>, the collection also follows the properties of its
/// items and reports them through it, which is what <c>[DependsOn]</c> on the collection needs: a selected
/// count or an enabled command then follows a change inside a row. Watching starts with the first listener and
/// stops with the last, so a collection used only as an item source pays nothing.
/// </remarks>
public sealed class ObservableRangeCollection<T> : ObservableCollection<T>, IItemChangeSource
{
    private readonly Dictionary<INotifyPropertyChanged, int> _tracked = new(ReferenceEqualityComparer.Instance);
    private EventHandler? _itemChanged;
    private int _listeners;
    private int _batchDepth;
    private bool _itemChangePending;

    /// <summary>
    /// Raised after a property of one of the items changed. The subscription is what starts watching the items,
    /// so the collection follows them only while somebody depends on their state.
    /// </summary>
    public event EventHandler? ItemChanged
    {
        add
        {
            _ = value ?? throw new ArgumentNullException(nameof(value));

            if (_listeners++ == 0)
            {
                TrackAll();
            }

            _itemChanged += value;
        }

        remove
        {
            _itemChanged -= value;

            if (_listeners > 0 && --_listeners == 0)
            {
                UntrackAll();
            }
        }
    }

    /// <summary>
    /// Defers <c>ItemChanged</c> until the scope is disposed, so a bulk update of the rows raises one
    /// notification instead of one per item. A dependent member then recomputes once, which turns a loop over
    /// the whole list from a quadratic cost into a single pass.
    /// </summary>
    /// <returns>Scope that ends the batch; nested scopes are counted.</returns>
    /// <remarks>
    /// <see cref="ObservableCollection{T}.CollectionChanged"/> is not deferred: the view has to see the
    /// structure at once, and only the state of the items is coalesced. A scope disposed in a <c>finally</c>
    /// by <c>using</c> releases what was collected even when the body throws.
    /// </remarks>
    /// <example>
    /// <code>
    /// using (Rows.Batch())
    /// {
    ///     foreach (var row in Rows)
    ///     {
    ///         row.IsSelected = true;   // one ItemChanged for the whole list
    ///     }
    /// }
    /// </code>
    /// </example>
    public IDisposable Batch()
    {
        _batchDepth++;

        return new BatchScope(this);
    }

    /// <summary>
    /// Appends <paramref name="items"/> and raises one <see cref="NotifyCollectionChangedAction.Reset"/>.
    /// </summary>
    public void AddRange(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var added = items as IReadOnlyCollection<T> ?? items.ToList();

        if (added.Count == 0)
        {
            return;
        }

        CheckReentrancy();

        foreach (var item in added)
        {
            Items.Add(item);
        }

        NotifyReset();
    }

    /// <summary>
    /// Replaces the whole content with <paramref name="items"/> and raises one reset, even when the
    /// collection was empty before.
    /// </summary>
    public void ReplaceAll(IEnumerable<T> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var replacement = items as IReadOnlyCollection<T> ?? items.ToList();

        CheckReentrancy();

        Items.Clear();
        foreach (var item in replacement)
        {
            Items.Add(item);
        }

        NotifyReset();
    }

    /// <summary>
    /// Sorts the collection in place and raises one reset.
    /// </summary>
    public void ApplySort(IComparer<T> comparer)
    {
        ArgumentNullException.ThrowIfNull(comparer);

        CheckReentrancy();

        // Items is the backing List<T> created by ObservableCollection; sorting it avoids the full copy
        // this method used to make.
        ((List<T>)Items).Sort(comparer);

        NotifyReset();
    }

    /// <summary>
    /// Sorts the collection in place with a comparison and raises one reset.
    /// </summary>
    public void ApplySort(Comparison<T> comparison)
    {
        ArgumentNullException.ThrowIfNull(comparison);

        ApplySort(Comparer<T>.Create(comparison));
    }

    /// <summary>
    /// Removes every item that matches <paramref name="predicate"/> and raises one reset.
    /// </summary>
    /// <returns>Number of removed items.</returns>
    public int RemoveAll(Predicate<T> predicate)
    {
        ArgumentNullException.ThrowIfNull(predicate);

        CheckReentrancy();

        var write = 0;

        // Compact in one pass: calling RemoveAt for every match would shift the tail each time and turn
        // clearing a large collection into a quadratic operation.
        for (var read = 0; read < Items.Count; read++)
        {
            if (!predicate(Items[read]))
            {
                if (read != write)
                {
                    Items[write] = Items[read];
                }

                write++;
            }
        }

        var removed = Items.Count - write;

        if (removed > 0)
        {
            if (write == 0)
            {
                Items.Clear();
            }
            else
            {
                // The backing store is a List<T>; removing the tail in one call keeps the operation
                // linear even when the predicate matches the front half.
                ((List<T>)Items).RemoveRange(write, removed);
            }

            NotifyReset();
        }

        return removed;
    }

    /// <summary>
    /// Updates the content to <paramref name="items"/> while keeping the instances the collection already
    /// holds: an item with the same key is reused, so a selection, a focused row and a bound detail view
    /// survive the refresh.
    /// </summary>
    /// <typeparam name="TKey">Type of the key that identifies an item.</typeparam>
    /// <param name="items">The new content, in the order it should appear.</param>
    /// <param name="keySelector">Reads the key of an item.</param>
    /// <param name="update">
    /// Copies the changed values of the incoming item into the reused one; <c>null</c> keeps the reused
    /// instance untouched.
    /// </param>
    /// <remarks>
    /// Raises <c>Remove</c>, <c>Insert</c> and <c>Move</c> for the items that actually change place instead of
    /// one <see cref="NotifyCollectionChangedAction.Reset"/>, so a bound list keeps its scroll and its
    /// selection. The order is restored by moves, which costs more on a list that is completely reordered;
    /// a refresh that keeps the order costs one pass.
    /// </remarks>
    public void SyncBy<TKey>(IEnumerable<T> items, Func<T, TKey> keySelector, Action<T, T>? update = null)
      where TKey : notnull
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(keySelector);

        CheckReentrancy();

        var source = items as IReadOnlyList<T> ?? items.ToList();
        var known = new Dictionary<TKey, T>(Count, EqualityComparer<TKey>.Default);

        foreach (var existing in Items)
        {
            // A duplicate key in the current content is a data error, not a reason to throw: the first one wins.
            _ = known.TryAdd(keySelector(existing), existing);
        }

        var target = new List<T>(source.Count);

        foreach (var incoming in source)
        {
            if (known.Remove(keySelector(incoming), out var existing))
            {
                update?.Invoke(existing, incoming);
                target.Add(existing);
            }
            else
            {
                target.Add(incoming);
            }
        }

        // No old item is missing from the target in the common refresh: skipping this set saves a
        // dictionary-sized allocation per sync, and nothing has to be removed.
        if (known.Count > 0)
        {
            var kept = new HashSet<T>(target, ReferenceComparer.Instance);

            for (var index = Items.Count - 1; index >= 0; index--)
            {
                if (!kept.Contains(Items[index]))
                {
                    RemoveAt(index);
                }
            }
        }

        // A list that is almost completely reordered would cost one scan of the list per move, so it is
        // rebuilt with a single reset instead: the view loses its scroll for a moment, but a reversed
        // list of a thousand rows stops making a million comparisons.
        if (KeptOrder(Items, target) is { } order && Displaced(order) is var displaced
          && displaced > 16 && displaced > target.Count / 2)
        {
            ReplaceAll(target);

            return;
        }

        for (var index = 0; index < target.Count; index++)
        {
            var wanted = target[index];

            if (index < Items.Count && ReferenceEquals(Items[index], wanted))
            {
                continue;
            }

            var current = IndexOfReference(wanted);

            if (current >= 0)
            {
                Move(current, index);
                continue;
            }

            Insert(index, wanted);
        }

        while (Items.Count > target.Count)
        {
            RemoveAt(Items.Count - 1);
        }
    }

    /// <summary>
    /// Reads where every item the collection holds sits in the target order, or <c>null</c> when the
    /// order cannot be read (an item the target does not contain).
    /// </summary>
    private static int[]? KeptOrder(IList<T> items, List<T> target)
    {
        // A value type is copied on the way into the dictionary, so the instances could not be followed.
        if (items.Count == 0 || typeof(T).IsValueType)
        {
            return null;
        }

        var positions = new Dictionary<object, int>(target.Count, ReferenceEqualityComparer.Instance);

        for (var index = 0; index < target.Count; index++)
        {
            positions[target[index]!] = index;
        }

        var order = new int[items.Count];

        for (var index = 0; index < items.Count; index++)
        {
            if (!positions.TryGetValue(items[index]!, out var position))
            {
                return null;
            }

            order[index] = position;
        }

        return order;
    }

    /// <summary>
    /// Number of items that have to move: everything outside the longest run that is already in order.
    /// </summary>
    private static int Displaced(int[] order)
    {
        var tails = new int[order.Length];
        var length = 0;

        foreach (var position in order)
        {
            var index = Array.BinarySearch(tails, 0, length, position);

            if (index < 0)
            {
                index = ~index;
            }

            tails[index] = position;

            if (index == length)
            {
                length++;
            }
        }

        return order.Length - length;
    }

    private int IndexOfReference(T item)
    {
        for (var index = 0; index < Items.Count; index++)
        {
            if (ReferenceEquals(Items[index], item))
            {
                return index;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    protected override void OnCollectionChanged(NotifyCollectionChangedEventArgs e)
    {
        if (_listeners > 0)
        {
            Follow(e);
        }

        base.OnCollectionChanged(e);
    }

    /// <summary>
    /// Keeps the item subscriptions in agreement with the composition, with no event parsing on each <c>Add</c>.
    /// </summary>
    private void Follow(NotifyCollectionChangedEventArgs e)
    {
        switch (e.Action)
        {
            case NotifyCollectionChangedAction.Add:
                Attach(e.NewItems);
                break;

            case NotifyCollectionChangedAction.Remove:
                Detach(e.OldItems);
                break;

            case NotifyCollectionChangedAction.Replace:
                Detach(e.OldItems);
                Attach(e.NewItems);
                break;

            case NotifyCollectionChangedAction.Reset:
                // The content was replaced as a whole (AddRange, ReplaceAll, synchronisation): one pass.
                TrackAll();
                break;
        }
    }

    private void Attach(IList? items)
    {
        if (items is null)
        {
            return;
        }

        foreach (var item in items)
        {
            Attach(item);
        }
    }

    private void Detach(IList? items)
    {
        if (items is null)
        {
            return;
        }

        foreach (var item in items)
        {
            Detach(item);
        }
    }

    private void Attach(object? item)
    {
        if (item is not INotifyPropertyChanged notifier)
        {
            return;
        }

        if (_tracked.TryGetValue(notifier, out var count))
        {
            // The same instance may sit in the collection twice.
            _tracked[notifier] = count + 1;
            return;
        }

        _tracked.Add(notifier, 1);
        notifier.PropertyChanged += OnItemPropertyChanged;
    }

    private void Detach(object? item)
    {
        if (item is not INotifyPropertyChanged notifier || !_tracked.TryGetValue(notifier, out var count))
        {
            return;
        }

        if (count > 1)
        {
            _tracked[notifier] = count - 1;
            return;
        }

        _tracked.Remove(notifier);
        notifier.PropertyChanged -= OnItemPropertyChanged;
    }

    private void TrackAll()
    {
        UntrackAll();

        foreach (var item in Items)
        {
            Attach(item);
        }
    }

    private void UntrackAll()
    {
        foreach (var notifier in _tracked.Keys)
        {
            notifier.PropertyChanged -= OnItemPropertyChanged;
        }

        _tracked.Clear();
    }

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        _ = e;

        if (_batchDepth > 0)
        {
            // Inside a batch the changes are collected and one is raised on the way out.
            _itemChangePending = true;
            return;
        }

        RaiseItemChanged();
    }

    private void RaiseItemChanged()
    {
        _itemChangePending = false;
        _itemChanged?.Invoke(this, EventArgs.Empty);
    }

    private void EndBatch()
    {
        if (_batchDepth == 0)
        {
            return;
        }

        if (--_batchDepth > 0 || !_itemChangePending)
        {
            return;
        }

        RaiseItemChanged();
    }

    /// <summary>
    /// Ends one batch when it is disposed; a second dispose does nothing.
    /// </summary>
    private sealed class BatchScope : IDisposable
    {
        private ObservableRangeCollection<T>? _owner;

        public BatchScope(ObservableRangeCollection<T> owner) => _owner = owner;

        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            owner?.EndBatch();
        }
    }

    private void NotifyReset()
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }

    /// <summary>
    /// Instances are compared by reference: a view model may override <c>Equals</c>.
    /// </summary>
    private sealed class ReferenceComparer : IEqualityComparer<T>
    {
        public static readonly ReferenceComparer Instance = new();

        public bool Equals(T? left, T? right) => ReferenceEquals(left, right);

        public int GetHashCode(T item) => RuntimeHelpers.GetHashCode(item);
    }
}
