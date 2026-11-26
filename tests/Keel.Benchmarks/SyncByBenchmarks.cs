using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// The two shapes of <see cref="ObservableRangeCollection{T}.SyncBy{TKey}"/>: a handful of moved rows and a
/// completely reversed list. The second one is expected to take the single reset path instead of moving every
/// row.
/// </summary>
[MemoryDiagnoser]
public class SyncByBenchmarks
{
    private const int Count = 10_000;

    private Row[] _base = null!;
    private ObservableRangeCollection<Row> _rows = null!;
    private List<Row> _smallDiff = null!;
    private List<Row> _reversed = null!;

    [GlobalSetup]
    public void Setup()
    {
        _base = Enumerable.Range(0, Count).Select(index => new Row(index)).ToArray();
    }

    [IterationSetup]
    public void SetupIteration()
    {
        _rows = new ObservableRangeCollection<Row>();
        _rows.AddRange(_base);

        _smallDiff = new List<Row>(_base);
        (_smallDiff[10], _smallDiff[20]) = (_smallDiff[20], _smallDiff[10]);

        _reversed = Enumerable.Reverse(_base).ToList();
    }

    [Benchmark]
    public void SmallDiff() => _rows.SyncBy(_smallDiff, row => row.Id);

    [Benchmark]
    public void FullPermutation() => _rows.SyncBy(_reversed, row => row.Id);

    private sealed class Row
    {
        public Row(int id) => Id = id;

        public int Id { get; }
    }
}
