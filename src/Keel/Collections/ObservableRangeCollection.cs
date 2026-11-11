using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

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

    private void NotifyReset()
    {
        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
