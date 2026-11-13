using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Keel.Collections;

/// <summary>
/// <see cref="ObservableCollection{T}"/> that can change many items at once and raises a single
/// <see cref="NotifyCollectionChangedAction.Reset"/> instead of one event per item, so a bound
/// <c>ItemsControl</c> rebuilds once.
/// </summary>
public class ObservableRangeCollection<T> : ObservableCollection<T>
{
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

        var sorted = this.ToList();
        sorted.Sort(comparer);

        CheckReentrancy();

        for (var index = 0; index < sorted.Count; index++)
        {
            Items[index] = sorted[index];
        }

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

        var removed = 0;

        CheckReentrancy();

        for (var index = Items.Count - 1; index >= 0; index--)
        {
            if (predicate(Items[index]))
            {
                Items.RemoveAt(index);
                removed++;
            }
        }

        if (removed > 0)
        {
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
            // Дубликат ключа в текущем содержимом — ошибка данных, а не повод бросить: побеждает первый.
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

        var kept = new HashSet<T>(target, ReferenceComparer.Instance);

        for (var index = Items.Count - 1; index >= 0; index--)
        {
            if (!kept.Contains(Items[index]))
            {
                RemoveAt(index);
            }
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
