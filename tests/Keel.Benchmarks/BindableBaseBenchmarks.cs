using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// Property notification on the hot path of every screen: one model without a dependent member and one whose
/// generated override raises a second notification.
/// </summary>
[MemoryDiagnoser]
public partial class BindableBaseBenchmarks
{
    private const int Iterations = 1_000_000;

    private readonly PlainModel _plain = new();
    private readonly DependentModel _dependent = new();

    [Benchmark(OperationsPerInvoke = Iterations)]
    public void SetWithoutDependent()
    {
        for (var index = 0; index < Iterations; index++)
        {
            _plain.Value = index;
        }
    }

    [Benchmark(OperationsPerInvoke = Iterations)]
    public void SetWithDependent()
    {
        for (var index = 0; index < Iterations; index++)
        {
            _dependent.Value = index;
        }
    }

    private sealed partial class PlainModel : BindableBase
    {
        [Observable]
        private int _value;
    }

    private sealed partial class DependentModel : BindableBase
    {
        [Observable]
        private int _value;

        [DependsOn(nameof(Value))]
        public int Dependent => _value;
    }
}
