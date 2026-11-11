using System.Collections.Specialized;
using Keel.Models;

namespace Keel.Tests;

public class ObservableDictionaryTests
{
    [Fact]
    public void Indexer_AddsItem_AndRaisesAdd()
    {
        var dictionary = new ObservableDictionary<string, int>();
        var actions = new List<NotifyCollectionChangedAction>();
        dictionary.CollectionChanged += (_, args) => actions.Add(args.Action);

        dictionary["a"] = 1;

        Assert.Equal(1, dictionary["a"]);
        Assert.Equal(new[] { NotifyCollectionChangedAction.Add }, actions);
        Assert.Single(dictionary);
    }

    [Fact]
    public void Indexer_ReplacesItem_AndRaisesReplace()
    {
        var dictionary = new ObservableDictionary<string, int>();
        var actions = new List<NotifyCollectionChangedAction>();
        dictionary["a"] = 1;
        dictionary.CollectionChanged += (_, args) => actions.Add(args.Action);

        dictionary["a"] = 2;

        Assert.Equal(2, dictionary["a"]);
        Assert.Equal(new[] { NotifyCollectionChangedAction.Replace }, actions);
        Assert.Single(dictionary);
    }

    [Fact]
    public void Indexer_WithSameValue_DoesNotRaise()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };
        var raised = 0;
        dictionary.CollectionChanged += (_, _) => raised++;

        dictionary["a"] = 1;

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Add_WithDuplicateKey_Throws()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };

        Assert.Throws<ArgumentException>(() => dictionary.Add("a", 2));
    }

    [Fact]
    public void AddRange_PreservesTheComparer_WhenTheDictionaryIsEmpty()
    {
        var dictionary = new ObservableDictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        dictionary.AddRange(new Dictionary<string, int> { ["Key"] = 1 });

        Assert.True(dictionary.ContainsKey("key"));
    }

    [Fact]
    public void Remove_WithUnknownKey_ReturnsFalse_AndDoesNotRaise()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };
        var raised = 0;
        dictionary.CollectionChanged += (_, _) => raised++;

        Assert.False(dictionary.Remove("unknown"));
        Assert.Equal(0, raised);
        Assert.Single(dictionary);
    }

    [Fact]
    public void Remove_ExistingKey_ReturnsTrue_AndRaisesReset()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };
        var actions = new List<NotifyCollectionChangedAction>();
        dictionary.CollectionChanged += (_, args) => actions.Add(args.Action);

        Assert.True(dictionary.Remove("a"));
        Assert.Equal(new[] { NotifyCollectionChangedAction.Reset }, actions);
        Assert.Empty(dictionary);
    }

    [Fact]
    public void Clear_OnEmptyDictionary_DoesNotRaise()
    {
        var dictionary = new ObservableDictionary<string, int>();
        var raised = 0;
        dictionary.CollectionChanged += (_, _) => raised++;

        dictionary.Clear();

        Assert.Equal(0, raised);
    }

    [Fact]
    public void Changes_RaisePropertyChangedForEveryAffectedProperty()
    {
        var dictionary = new ObservableDictionary<string, int>();
        var properties = new List<string?>();
        dictionary.PropertyChanged += (_, args) => properties.Add(args.PropertyName);

        dictionary["a"] = 1;

        Assert.Contains("Count", properties);
        Assert.Contains("Item[]", properties);
        Assert.Contains("Keys", properties);
        Assert.Contains("Values", properties);
    }

    [Fact]
    public void Replace_NotifiesTheIndexer_ButNotCount()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };
        var properties = new List<string?>();
        dictionary.PropertyChanged += (_, args) => properties.Add(args.PropertyName);

        dictionary["a"] = 2;

        Assert.Equal(new[] { "Item[]" }, properties);
    }

    [Fact]
    public void AddRange_WithExistingKey_Throws()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };

        Assert.Throws<ArgumentException>(() =>
            dictionary.AddRange(new Dictionary<string, int> { ["a"] = 2 }));
    }

    [Fact]
    public void TryGetValue_ReturnsStoredValue()
    {
        var dictionary = new ObservableDictionary<string, int> { ["a"] = 1 };

        Assert.True(dictionary.TryGetValue("a", out var value));
        Assert.Equal(1, value);
        Assert.False(dictionary.TryGetValue("b", out _));
    }
}
