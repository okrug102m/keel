using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// Property notification on the hot path of every screen: one model without a dependent member and one whose
/// generated-style override raises a second notification.
/// </summary>
[MemoryDiagnoser]
public class BindableBaseBenchmarks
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

    private sealed class PlainModel : BindableBase
    {
        private int _value;

        public int Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }
    }

    private sealed class DependentModel : BindableBase
    {
        private int _value;

        public int Value
        {
            get => _value;
            set => SetProperty(ref _value, value);
        }

        [DependsOn(nameof(Value))]
        public int Dependent => _value;

        // The generated override has this shape; the benchmark project does not run the generator, so the
        // notification is written here to measure the same path.
        protected override void RaiseDependentNotifications(string? propertyName)
        {
            base.RaiseDependentNotifications(propertyName);

            if (propertyName is null or nameof(Value))
            {
                if (MarkDependentNotified(nameof(Dependent)))
                {
                    OnPropertyChanged(nameof(Dependent));
                }
            }
        }
    }
}
