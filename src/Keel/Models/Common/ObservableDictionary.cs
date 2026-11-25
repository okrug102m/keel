using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;


namespace Keel.Models.Common;

/// <summary>
/// Dictionary that raises collection and property change notifications.
/// </summary>
public sealed class ObservableDictionary<TKey, TValue> :
  IDictionary<TKey, TValue>,
  IReadOnlyDictionary<TKey, TValue>,
  INotifyCollectionChanged,
  INotifyPropertyChanged
  where TKey : notnull
{
    private IDictionary<TKey, TValue> _dictionary;

    public ObservableDictionary()
      : this(new Dictionary<TKey, TValue>())
    {
    }

    public ObservableDictionary(IDictionary<TKey, TValue> source)
    {
        _dictionary = new Dictionary<TKey, TValue>(source ?? throw new ArgumentNullException(nameof(source)));
    }

    public ObservableDictionary(IEqualityComparer<TKey> comparer)
    {
        _dictionary = new Dictionary<TKey, TValue>(comparer);
    }

    public ObservableDictionary(IDictionary<TKey, TValue> source, IEqualityComparer<TKey> comparer)
    {
        _dictionary = new Dictionary<TKey, TValue>(
          source ?? throw new ArgumentNullException(nameof(source)),
          comparer);
    }

    public ObservableDictionary(int capacity)
    {
        _dictionary = new Dictionary<TKey, TValue>(capacity);
    }

    public ObservableDictionary(int capacity, IEqualityComparer<TKey> comparer)
    {
        _dictionary = new Dictionary<TKey, TValue>(capacity, comparer);
    }

    public event NotifyCollectionChangedEventHandler? CollectionChanged;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int Count => _dictionary.Count;

    public bool IsReadOnly => _dictionary.IsReadOnly;

    public ICollection<TKey> Keys => _dictionary.Keys;

    IEnumerable<TKey> IReadOnlyDictionary<TKey, TValue>.Keys => _dictionary.Keys;

    public ICollection<TValue> Values => _dictionary.Values;

    IEnumerable<TValue> IReadOnlyDictionary<TKey, TValue>.Values => _dictionary.Values;

    public TValue this[TKey key]
    {
        get => _dictionary[key];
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

        // The dictionary is never replaced: its comparer is part of the instance contract.
        foreach (var key in items.Keys)
        {
            if (_dictionary.ContainsKey(key))
            {
                throw new ArgumentException(
                  string.Format(CultureInfo.InvariantCulture, ErrorMessages.DuplicateKey, key), nameof(items));
            }
        }

        foreach (var item in items)
        {
            _dictionary.Add(item);
        }

        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Add, items.ToArray()));
    }

    public bool Remove(TKey key)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (!_dictionary.Remove(key))
        {
            return false;
        }

        OnCollectionChanged();
        return true;
    }

    public bool Remove(KeyValuePair<TKey, TValue> item)
    {
        if (!_dictionary.TryGetValue(item.Key, out var value) || !Equals(value, item.Value))
        {
            return false;
        }

        return Remove(item.Key);
    }

    public bool ContainsKey(TKey key)
    {
        return _dictionary.ContainsKey(key);
    }

    public bool Contains(KeyValuePair<TKey, TValue> item)
    {
        return _dictionary.Contains(item);
    }

    public bool TryGetValue(TKey key, out TValue value)
    {
        return _dictionary.TryGetValue(key, out value!);
    }

    public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
    {
        _dictionary.CopyTo(array, arrayIndex);
    }

    public void Clear()
    {
        if (_dictionary.Count == 0)
        {
            return;
        }

        _dictionary.Clear();
        OnCollectionChanged();
    }

    /// <summary>
    /// Drops every entry without a notification: a disposed owner has no UI left to tell, and a subscriber
    /// must not be called on the thread that happens to run the disposal.
    /// </summary>
    internal void ClearSilently() => _dictionary.Clear();

    public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
    {
        return _dictionary.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    private void Insert(TKey key, TValue value, bool add)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (_dictionary.TryGetValue(key, out var current))
        {
            if (add)
            {
                throw new ArgumentException(
                  string.Format(CultureInfo.InvariantCulture, ErrorMessages.DuplicateKey, key), nameof(key));
            }

            if (EqualityComparer<TValue>.Default.Equals(current, value))
            {
                return;
            }

            _dictionary[key] = value;
            OnCollectionChanged(
              new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Replace,
                new KeyValuePair<TKey, TValue>(key, value),
                new KeyValuePair<TKey, TValue>(key, current)),
              countChanged: false);
        }
        else
        {
            _dictionary[key] = value;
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
