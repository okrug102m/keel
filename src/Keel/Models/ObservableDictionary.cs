using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Keel.Models;

/// <summary>Dictionary that raises collection and property change notifications.</summary>
public class ObservableDictionary<TKey, TValue> :
  IDictionary<TKey, TValue>,
  IReadOnlyDictionary<TKey, TValue>,
  INotifyCollectionChanged,
  INotifyPropertyChanged
  where TKey : notnull
{
    private IDictionary<TKey, TValue> dictionary;

    public ObservableDictionary()
      : this(new Dictionary<TKey, TValue>())
    {
    }

    public ObservableDictionary(IDictionary<TKey, TValue> source)
    {
        dictionary = new Dictionary<TKey, TValue>(source ?? throw new ArgumentNullException(nameof(source)));
    }

    public ObservableDictionary(IEqualityComparer<TKey> comparer)
    {
        dictionary = new Dictionary<TKey, TValue>(comparer);
    }

    public ObservableDictionary(IDictionary<TKey, TValue> source, IEqualityComparer<TKey> comparer)
    {
        dictionary = new Dictionary<TKey, TValue>(
          source ?? throw new ArgumentNullException(nameof(source)),
          comparer);
    }

    public ObservableDictionary(int capacity)
    {
        dictionary = new Dictionary<TKey, TValue>(capacity);
    }

    public ObservableDictionary(int capacity, IEqualityComparer<TKey> comparer)
    {
        dictionary = new Dictionary<TKey, TValue>(capacity, comparer);
    }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Count => dictionary.Count;

    public bool IsReadOnly => dictionary.IsReadOnly;

    public ICollection<TKey> Keys => dictionary.Keys;

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => dictionary.Keys;

    public ICollection<TValue> Values => dictionary.Values;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => dictionary.Values;

    public TValue this[TKey key]
    {
        get => dictionary[key];
        set => Insert(key, value, add: false);
    }

    public void Add(TKey key, TValue value)
    {
        Insert(key, value, add: true);
    }

    public void Add(KeyValuePair<TKey, TValue> item)
    {
        Insert(item.Key, item.Value, add: true);
    }

    public void AddRange(IDictionary<TKey, TValue> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (items.Count == 0)
        {
            return;
        }

        if (dictionary.Count == 0)
        {
            dictionary = new Dictionary<TKey, TValue>(items);
        }
        else
        {
            foreach (var key in items.Keys)
            {
                if (dictionary.ContainsKey(key))
                {
                    throw new ArgumentException($"An item with the key '{key}' has already been added.", nameof(items));
                }
            }

            foreach (var item in items)
            {
                dictionary.Add(item);
            }
        }

        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, items.ToArray()));
    }

    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!dictionary.Remove(key))
        {
            return false;
        }

        OnCollectionChanged();
        return true;
    }

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!dictionary.TryGetValue(item.Key, out var value) || !Equals(value, item.Value))
        {
            return false;
        }

        return Remove(item.Key);
    }

    public bool ContainsKey(TKey key)
    {
        return dictionary.ContainsKey(key);
    }

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        return dictionary.Contains(item);
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        return dictionary.TryGetValue(key, out value!);
    }

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        dictionary.CopyTo(array, arrayIndex);
    }

    public void Clear()
    {
        if (dictionary.Count == 0)
        {
            return;
        }

        dictionary.Clear();
        OnCollectionChanged();
    }

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        return dictionary.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private void Insert(TKey key, TValue value, bool add)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (dictionary.TryGetValue(key, out var current))
        {
            if (add)
            {
                throw new ArgumentException($"An item with the key '{key}' has already been added.", nameof(key));
            }

            if (EqualityComparer<TValue>.Default.Equals(current, value))
            {
                return;
            }

            dictionary[key] = value;
            OnCollectionChanged(
              new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Replace,
                new KeyValuePair<TKey, TValue>(key, value),
                new KeyValuePair<TKey, TValue>(key, current)),
              countChanged: false);
        }
        else
        {
            dictionary[key] = value;
            OnCollectionChanged(
              new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Add,
                new KeyValuePair<TKey, TValue>(key, value)));
        }
    }

    private void OnCollectionChanged()
    {
        OnCollectionChanged(
          new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset),
          countChanged: true);
    }

    private void OnCollectionChanged(NotifyCollectionChangedEventArgs args, bool countChanged = true)
    {
        if (countChanged)
        {
            OnPropertyChanged(nameof(Count));
            OnPropertyChanged(nameof(Keys));
            OnPropertyChanged(nameof(Values));
        }

        OnPropertyChanged("Item[]");
        CollectionChanged?.Invoke(this, args);
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
