using BenchmarkDotNet.Attributes;
using Keel.Services.Storage;

namespace Keel.Benchmarks;

/// <summary>
/// The read that used to wait for <c>MissingGrace</c> when the root existed and the key did not. The key stays
/// missing; the benchmark is the regression guard for the immediate <c>Missing</c> answer.
/// </summary>
[MemoryDiagnoser]
public class FileAppStorageBenchmarks
{
    private string _folder = null!;
    private FileAppStorage _storage = null!;

    [GlobalSetup]
    public void Setup()
    {
        _folder = Path.Combine(Path.GetTempPath(), "keel-bench-storage-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_folder);
        _storage = new FileAppStorage(_folder);
    }

    [GlobalCleanup]
    public void Cleanup() => Directory.Delete(_folder, recursive: true);

    [Benchmark]
    public async Task<string?> ReadMissingKey()
    {
        return await _storage.ReadTextAsync(AppStorageRoot.AppData, "missing/key").ConfigureAwait(false);
    }
}
