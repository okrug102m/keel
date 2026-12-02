using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

[MemoryDiagnoser]
[ShortRunJob]
public class RemoveAllBenchmarks
{
    private readonly ObservableRangeCollection<int> _items = new();

    [IterationSetup]
    public void Setup()
    {
        _items.Clear();

        for (var index = 0; index < 10_000; index++)
        {
            _items.Add(index);
        }
    }

    [Benchmark]
    public int RemoveAll() => _items.RemoveAll(value => value < 5_000);
}
