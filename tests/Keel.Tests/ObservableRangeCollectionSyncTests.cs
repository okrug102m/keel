using System.Collections.Specialized;
using System.Globalization;
using Keel.Collections;

namespace Keel.Tests;

public class ObservableRangeCollectionSyncTests
{
    private static Row Make(int id, string text) => new(id, text);

    private static List<NotifyCollectionChangedAction> RecordActions(ObservableRangeCollection<Row> collection)
    {
        List<NotifyCollectionChangedAction> actions = [];
        collection.CollectionChanged += (_, args) => actions.Add(args.Action);

        return actions;
    }

    [Fact]
    public void SyncBy_ReusesTheInstancesAndUpdatesTheirValues()
    {
        var first = Make(1, "one");
        var second = Make(2, "two");
        var collection = new ObservableRangeCollection<Row> { first, second };
        var actions = RecordActions(collection);

        collection.SyncBy(
          [Make(1, "one!"), Make(2, "two!")],
          row => row.Id,
          (existing, incoming) => existing.Text = incoming.Text);

        Assert.Same(first, collection[0]);
        Assert.Same(second, collection[1]);
        Assert.Equal("one!", first.Text);
        Assert.Equal("two!", second.Text);
        Assert.Empty(actions);
    }

    [Fact]
    public void SyncBy_FollowsTheSourceOrderWithMoves()
    {
        var first = Make(1, "one");
        var second = Make(2, "two");
        var third = Make(3, "three");
        var collection = new ObservableRangeCollection<Row> { first, second, third };
        var actions = RecordActions(collection);

        collection.SyncBy([third, first, second], row => row.Id);

        Assert.Equal([third, first, second], collection);
        Assert.Equal([NotifyCollectionChangedAction.Move], actions);
    }

    [Fact]
    public void SyncBy_RemovesTheItemsThatAreGone()
    {
        var first = Make(1, "one");
        var second = Make(2, "two");
        var collection = new ObservableRangeCollection<Row> { first, second };
        var actions = RecordActions(collection);

        collection.SyncBy([second], row => row.Id);

        Assert.Equal([second], collection);
        Assert.Single(actions);
        Assert.Equal(NotifyCollectionChangedAction.Remove, actions[0]);
    }

    [Fact]
    public void SyncBy_InsertsNewItemsAndKeepsTheSelectedInstance()
    {
        var first = Make(1, "one");
        var third = Make(3, "three");
        var collection = new ObservableRangeCollection<Row> { first };
        var selected = first;

        collection.SyncBy([first, third], row => row.Id);

        Assert.Equal([first, third], collection);
        Assert.Same(selected, collection[0]);
    }

    [Fact]
    public void SyncBy_WithoutUpdate_KeepsTheOldValues()
    {
        var first = Make(1, "one");
        var collection = new ObservableRangeCollection<Row> { first };

        collection.SyncBy([Make(1, "changed")], row => row.Id);

        Assert.Same(first, collection[0]);
        Assert.Equal("one", first.Text);
    }

    [Fact]
    public void SyncBy_RebuildsAReversedSourceWithOneReset()
    {
        var rows = Enumerable.Range(0, 40).Select(index => Make(index, index.ToString(CultureInfo.InvariantCulture))).ToList();
        var collection = new ObservableRangeCollection<Row>();
        collection.AddRange(rows);
        var actions = RecordActions(collection);

        collection.SyncBy(Enumerable.Reverse(rows), row => row.Id);

        Assert.Equal(Enumerable.Reverse(rows), collection);
        Assert.Equal([NotifyCollectionChangedAction.Reset], actions);
    }

    [Fact]
    public void SyncBy_KeepsTheMovesWhenOnlyAFewRowsChangedPlace()
    {
        var rows = Enumerable.Range(0, 40).Select(index => Make(index, index.ToString(CultureInfo.InvariantCulture))).ToList();
        var collection = new ObservableRangeCollection<Row>();
        collection.AddRange(rows);
        var reordered = rows.ToList();
        var moved = reordered[^1];
        reordered.RemoveAt(reordered.Count - 1);
        reordered.Insert(0, moved);
        var actions = RecordActions(collection);

        collection.SyncBy(reordered, row => row.Id);

        Assert.Equal(reordered, collection);
        Assert.DoesNotContain(NotifyCollectionChangedAction.Reset, actions);
        Assert.Contains(NotifyCollectionChangedAction.Move, actions);
    }

    [Fact]
    public void SyncBy_WithAnEmptySource_ClearsTheCollection()
    {
        var collection = new ObservableRangeCollection<Row> { Make(1, "one"), Make(2, "two") };

        collection.SyncBy([], row => row.Id);

        Assert.Empty(collection);
    }

    public sealed class Row
    {
        public Row(int id, string text)
        {
            Id = id;
            Text = text;
        }

        public int Id { get; }

        public string Text { get; set; }
    }
}
