using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

[MemoryDiagnoser]
[ShortRunJob]
public class SortBenchmarks
{
    private readonly ObservableRangeCollection<int> _items = new();

    [IterationSetup]
    public void Setup()
    {
        _items.Clear();

        for (var index = 0; index < 10_000; index++)
        {
            _items.Add((index * 7919) % 10_000);
        }
    }

    [Benchmark]
    public void ApplySort() => _items.ApplySort(Comparer<int>.Default);
}
