using BenchmarkDotNet.Attributes;
using Keel.Services;

namespace Keel.Benchmarks;

/// <summary>
/// Publish path: the weak subscription is the common case for fragments, the strong one is what an
/// asynchronous handler uses.
/// </summary>
[MemoryDiagnoser]
public sealed class MessengerBenchmarks : IDisposable
{
    private readonly MessageService _weak = new();
    private readonly MessageService _strong = new();
    private int _received;

    [GlobalSetup]
    public void Setup()
    {
        _weak.Subscribe<int>(Listener.OnMessage);
        _strong.Subscribe<int>(value => _received += value, new Keel.Abstractions.MessageSubscription { Weak = false });
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _weak.Dispose();
        _strong.Dispose();
    }

    [Benchmark]
    public void PublishWeak() => _weak.Publish(1);

    [Benchmark]
    public void PublishStrong() => _strong.Publish(1);

    public sealed class Listener
    {
        public static void OnMessage(int message) => _ = message;
    }
}
