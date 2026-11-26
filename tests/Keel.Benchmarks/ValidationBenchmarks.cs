using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// The validation lookup that a generated setter runs for every member write. The plan is fixed; only the
/// number of members the current linear lookup has to walk changes.
/// </summary>
[MemoryDiagnoser]
public class ValidationBenchmarks
{
    private BenchValidationModel _model = null!;

    [Params(1, 10, 50)]
    public int RuleCount { get; set; }

    [GlobalSetup]
    public void Setup() => _model = new BenchValidationModel(RuleCount);

    [Benchmark(OperationsPerInvoke = 1_000)]
    public void ValidateOneValue()
    {
        for (var index = 0; index < 1_000; index++)
        {
            _model.Value = index;
        }
    }

    private sealed class BenchValidationModel : ValidatableBase
    {
        private readonly ValidationMember[] _members;
        private int _value;

        public BenchValidationModel(int memberCount)
        {
            var rules = ImmutableArray.Create<ValidationAttribute>(new RequiredAttribute());
            _members = new ValidationMember[memberCount];

            for (var index = 0; index < memberCount - 1; index++)
            {
                _members[index] = new ValidationMember($"Unused{index}", _ => null);
            }

            _members[memberCount - 1] = new ValidationMember(
              nameof(Value),
              owner => ((BenchValidationModel)owner)._value,
              rules);
        }

        public int Value
        {
            get => _value;
            set
            {
                _value = value;
                ValidateProperty(value, nameof(Value));
            }
        }

        protected override IReadOnlyList<ValidationMember> ValidationMembers => _members;
    }
}
