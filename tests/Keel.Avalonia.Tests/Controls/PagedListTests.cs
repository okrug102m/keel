using Avalonia.Controls;

namespace Keel.Avalonia.Tests;

public class PagedListTests
{
    [Fact]
    public void LoadMoreAddsTheNextPage() => AvaloniaTestHost.Run(() =>
    {
        var source = new PagedSource<int>(Page, pageSize: 2);
        var list = new PagedList { Source = source, AutoLoad = false };
        var window = AvaloniaTestHost.Show(list);

        try
        {
            Assert.False(source.HasLoaded);

            var loaded = Load(list);

            Assert.True(loaded);
            Assert.True(source.HasLoaded);
            Assert.Equal(2, source.Items.Count);
            Assert.True(list.HasMore);
            Assert.False(list.IsEmpty);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void AutoLoadRequestsTheFirstPage() => AvaloniaTestHost.Run(() =>
    {
        var source = new PagedSource<int>(Page, pageSize: 2);
        var list = new PagedList { Source = source };
        var window = AvaloniaTestHost.Show(list);

        try
        {
            PumpUntil(() => source.HasLoaded);

            Assert.Equal(2, source.Items.Count);
            Assert.True(list.HasMore);
            Assert.False(list.IsLoading);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void EmptyPageShowsTheEmptyState() => AvaloniaTestHost.Run(() =>
    {
        var source = new PagedSource<int>(
          (_, _, _) => Task.FromResult<IReadOnlyList<int>>([]),
          pageSize: 2);
        var list = new PagedList { Source = source, AutoLoad = false };
        var window = AvaloniaTestHost.Show(list);

        try
        {
            Assert.True(Load(list));
            Assert.True(source.HasLoaded);
            Assert.True(list.IsEmpty);
            Assert.False(list.HasMore);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void FailureIsReportedAndTheListIsNotEmpty() => AvaloniaTestHost.Run(() =>
    {
        var source = new PagedSource<int>(
          (_, _, _) => Task.FromException<IReadOnlyList<int>>(new InvalidOperationException("boom")),
          pageSize: 2);
        var list = new PagedList { Source = source, AutoLoad = false };
        var window = AvaloniaTestHost.Show(list);

        try
        {
            var loaded = Load(list);

            Assert.False(loaded);
            Assert.False(source.HasLoaded);
            Assert.False(list.IsEmpty);
            Assert.False(list.IsLoading);

            var layers = (Grid)list.Child!;
            var busy = (BusyHost)layers.Children[0];
            var error = ((Panel)busy.Child!).Children[2];

            Assert.True(error.IsVisible);
        }
        finally
        {
            window.Close();
        }
    });

    [Fact]
    public void SelectedItemFollowsTheList() => AvaloniaTestHost.Run(() =>
    {
        var source = new PagedSource<int>(Page, pageSize: 2);
        var list = new PagedList { Source = source, AutoLoad = false };
        var window = AvaloniaTestHost.Show(list);

        try
        {
            Assert.True(Load(list));

            list.SelectedItem = 1;
            AvaloniaTestHost.Relay();

            Assert.Equal(1, list.SelectedItem);
        }
        finally
        {
            window.Close();
        }
    });

    private static bool Load(PagedList list)
    {
        var task = list.LoadMoreAsync();

        PumpUntil(() => task.IsCompleted);

        return task.GetAwaiter().GetResult();
    }

    private static void PumpUntil(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 20 && !condition(); attempt++)
        {
            AvaloniaTestHost.Relay();
        }

        Assert.True(condition(), "The operation did not complete.");
    }

    private static Task<IReadOnlyList<int>> Page(int offset, int size, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var count = Math.Min(size, 10 - offset);

        return Task.FromResult<IReadOnlyList<int>>(
          count <= 0 ? [] : Enumerable.Range(offset, count).ToArray());
    }
}
