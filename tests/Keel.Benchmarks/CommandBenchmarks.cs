using BenchmarkDotNet.Attributes;
using Keel.Commands;

namespace Keel.Benchmarks;

/// <summary>
/// Command invocation, synchonous and asynchronous: the second is dominated by the state bookkeeping
/// <c>IsRunning</c> needs.
/// </summary>
[MemoryDiagnoser]
public class CommandBenchmarks
{
    private readonly RelayCommand _command = new(() => { });
    private readonly AsyncRelayCommand _asyncCommand = new(() => Task.CompletedTask);

    [Benchmark]
    public void ExecuteSync() => _command.Execute(null);

    [Benchmark]
    public Task ExecuteAsync() => _asyncCommand.ExecuteAsync(null);

    [Benchmark]
    public bool CanExecuteAsync() => _asyncCommand.CanExecute(null);
}
