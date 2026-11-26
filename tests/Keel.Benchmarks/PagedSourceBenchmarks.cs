using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// Paging cost and the current refresh behavior: <see cref="PagedSource{T}.RefreshAsync"/> while a page is in
/// flight clears the collection and returns immediately because the loader is still marked as running; the
/// in-flight page then appends its rows after the refresh.
/// </summary>
[MemoryDiagnoser]
public class PagedSourceBenchmarks
{
    private readonly int _pageSize = 20;

    [Benchmark]
    public async Task<int> LoadTenThousandRows()
    {
        var source = new PagedSource<int>(LoadPage, _pageSize);

        while (await source.LoadMoreAsync().ConfigureAwait(false))
        {
        }

        return source.Items.Count;
    }

    [Benchmark]
    public async Task<int> RefreshWhileLoadIsInFlight()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var source = new PagedSource<int>(FirstPageAfterGate(gate), _pageSize);

        var loading = source.LoadMoreAsync();
        var refreshing = source.RefreshAsync();
        gate.TrySetResult();

        await Task.WhenAll(loading, refreshing).ConfigureAwait(false);

        return source.Items.Count;
    }

    private static Task<IReadOnlyList<int>> LoadPage(int offset, int size, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var count = Math.Min(size, 10_000 - offset);

        return Task.FromResult<IReadOnlyList<int>>(
          count <= 0 ? [] : Enumerable.Range(offset, count).ToArray());
    }

    private static Func<int, int, CancellationToken, Task<IReadOnlyList<int>>> FirstPageAfterGate(
      TaskCompletionSource gate)
    {
        return async (offset, size, cancellationToken) =>
        {
            _ = offset;

            await gate.Task.WaitAsync(cancellationToken).ConfigureAwait(false);

            return Enumerable.Range(0, size).ToArray();
        };
    }
}
