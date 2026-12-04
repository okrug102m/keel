
namespace Keel.Tests;

public class PagedSourceTests
{
    [Fact]
    public async Task LoadsPageAfterPageUntilAShortOne()
    {
        var source = new PagedSource<int>(Page(45), pageSize: 20);

        Assert.True(await source.LoadMoreAsync());
        Assert.Equal(20, source.Items.Count);
        Assert.True(source.HasMore);

        Assert.True(await source.LoadMoreAsync());
        Assert.Equal(40, source.Items.Count);
        Assert.True(source.HasMore);

        Assert.True(await source.LoadMoreAsync());
        Assert.Equal(45, source.Items.Count);
        Assert.False(source.HasMore);

        Assert.False(await source.LoadMoreAsync());
        Assert.Equal(45, source.Items.Count);
    }

    [Fact]
    public async Task DropsTheRowsAnEarlierPageAlreadyBrought()
    {
        // An inclusive server range repeats the last row of the previous page.
        var calls = 0;
        var source = new PagedSource<int>(
          (offset, count, _) =>
          {
              calls++;

              return Task.FromResult<IReadOnlyList<int>>(calls == 1 ? [.. Rows(offset, count)] : [.. Rows(offset - 1, count)]);
          });

        await source.LoadMoreAsync();
        var added = await source.LoadMoreAsync();

        Assert.True(added);
        Assert.Equal(39, source.Items.Count);
        Assert.Equal(38, source.Items[^1]);
    }

    [Fact]
    public async Task AsksTheLoaderForTheOffsetOfTheLoadedRows()
    {
        var offsets = new List<int>();
        var source = new PagedSource<int>((offset, count, _) =>
        {
            offsets.Add(offset);

            return Task.FromResult<IReadOnlyList<int>>([.. Rows(offset, count)]);
        }, pageSize: 10);

        await source.LoadMoreAsync();
        await source.LoadMoreAsync();

        Assert.Equal([0, 10], offsets);
    }

    [Fact]
    public async Task DoesNotStartASecondRequestWhileOneIsRunning()
    {
        var release = new TaskCompletionSource<IReadOnlyList<int>>();
        var source = new PagedSource<int>((offset, _, _) =>
          offset == 0 ? release.Task : Task.FromResult<IReadOnlyList<int>>([]));

        var first = source.LoadMoreAsync();
        var second = await source.LoadMoreAsync();

        Assert.False(second);
        Assert.True(source.IsLoading);

        release.SetResult([1, 2]);

        Assert.True(await first);
        Assert.False(source.IsLoading);
    }

    [Fact]
    public async Task Refresh_EmptiesTheRowsAndLoadsTheFirstPageAgain()
    {
        var source = new PagedSource<int>(Page(45), pageSize: 20);

        await source.LoadMoreAsync();
        await source.LoadMoreAsync();
        Assert.Equal(40, source.Items.Count);

        await source.RefreshAsync();

        Assert.Equal(20, source.Items.Count);
        Assert.True(source.HasMore);
    }

    [Fact]
    public async Task Refresh_DiscardsThePageThatWasAlreadyInFlight()
    {
        var oldPage = new TaskCompletionSource<IReadOnlyList<int>>();
        var calls = 0;
        var source = new PagedSource<int>((offset, count, _) =>
        {
            calls++;

            return calls == 1 ? oldPage.Task : Task.FromResult<IReadOnlyList<int>>([.. Rows(offset, count)]);
        });

        var load = source.LoadMoreAsync();
        var refresh = source.RefreshAsync();

        oldPage.SetResult([100, 101, 102]);

        Assert.False(await load);
        Assert.True(await refresh);
        Assert.Equal(20, source.Items.Count);
        Assert.Equal(0, source.Items[0]);
        Assert.DoesNotContain(100, source.Items);
        Assert.False(source.IsLoading);
    }

    [Fact]
    public async Task ALoaderFailure_LeavesTheSourceUsable()
    {
        var calls = 0;
        var source = new PagedSource<int>((offset, count, _) =>
        {
            calls++;

            return calls == 1
              ? throw new InvalidOperationException("network")
              : Task.FromResult<IReadOnlyList<int>>([1, 2]);
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => source.LoadMoreAsync());

        Assert.False(source.IsLoading);
        Assert.Empty(source.Items);

        Assert.True(await source.LoadMoreAsync());
        Assert.Equal(2, source.Items.Count);
    }

    [Fact]
    public async Task Refresh_WhileAPageIsLoading_DoesNotRunTwoLoadersAtOnce()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var active = 0;
        var maximum = 0;

        var source = new PagedSource<int>(
          async (offset, count, _) =>
          {
              maximum = Math.Max(maximum, Interlocked.Increment(ref active));

              try
              {
                  if (offset == 0)
                  {
                      started.TrySetResult();
                      await release.Task;
                  }

                  return [.. Rows(offset, count)];
              }
              finally
              {
                  Interlocked.Decrement(ref active);
              }
          },
          pageSize: 2);

        var load = source.LoadMoreAsync();
        await started.Task.WaitAsync(TimeSpan.FromSeconds(5));

        var refresh = source.RefreshAsync();
        release.SetResult();

        Assert.False(await load.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(await refresh.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, maximum);
    }

    [Fact]
    public async Task HasLoaded_BecomesTrueAfterAnEmptyFirstPageToo()
    {
        var source = new PagedSource<int>(
          (_, _, _) => Task.FromResult<IReadOnlyList<int>>([]),
          pageSize: 2);

        Assert.False(source.HasLoaded);
        Assert.False(await source.LoadMoreAsync());
        Assert.True(source.HasLoaded);

        await source.RefreshAsync();

        Assert.True(source.HasLoaded);
    }

    private static int[] Rows(int offset, int count) => [.. Enumerable.Range(offset, count)];

    private static Func<int, int, CancellationToken, Task<IReadOnlyList<int>>> Page(int rows) =>
      (offset, count, _) => Task.FromResult<IReadOnlyList<int>>([.. Enumerable.Range(offset, Math.Min(count, rows - offset))]);
}
