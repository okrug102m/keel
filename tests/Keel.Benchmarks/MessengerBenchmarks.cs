using BenchmarkDotNet.Attributes;

namespace Keel.Benchmarks;

/// <summary>
/// Publish path: the weak subscription is the common case for fragments, the strong one is what an
/// asynchronous handler uses.
/// </summary>
[MemoryDiagnoser]
public class MessageBenchmarks : IDisposable
{
    private readonly MessageService _weak = new();
    private readonly MessageService _strong = new();
    private int _received;

    [GlobalSetup]
    public void Setup()
    {
        _weak.Subscribe<int>(OnMessage);
        _strong.Subscribe<int>(value => _received += value, new Keel.Models.Messaging.MessageSubscription { Weak = false });
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _weak.Dispose();
        _strong.Dispose();
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);
        Cleanup();
    }

    [Benchmark]
    public void PublishWeak() => _weak.Publish(1);

    [Benchmark]
    public void PublishStrong() => _strong.Publish(1);

    private static void OnMessage(int message) => _ = message;
}
