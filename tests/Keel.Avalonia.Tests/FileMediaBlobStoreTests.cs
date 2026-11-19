using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The disk cache of media bytes: a hit and a miss, the budget with LRU eviction, <c>Clear</c>, a restart
/// that restores the index, and concurrent access to one key.
/// </summary>
public class FileMediaBlobStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "keel-blob-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task SetThenGet_ReturnsTheSameBytes()
    {
        using var store = new FileMediaBlobStore(_folder);
        var bytes = Fill(1, 128);

        await store.SetAsync("file-1|preview", bytes);

        Assert.Equal(bytes, await store.GetAsync("file-1|preview"));
        Assert.Equal(128, await store.GetSizeAsync());
    }

    [Fact]
    public async Task GetAsync_Miss_ReturnsNull()
    {
        using var store = new FileMediaBlobStore(_folder);

        Assert.Null(await store.GetAsync("never-written"));
        Assert.Null(await store.GetAsync("   "));
    }

    [Fact]
    public async Task SetAsync_EmptyBytes_AreIgnored()
    {
        using var store = new FileMediaBlobStore(_folder);

        await store.SetAsync("file-1|preview", []);
        await store.SetAsync("   ", Fill(1, 10));

        Assert.Null(await store.GetAsync("file-1|preview"));
        Assert.Equal(0, await store.GetSizeAsync());
    }

    [Fact]
    public async Task VariantsOfOneFile_AreSeparateRecords()
    {
        using var store = new FileMediaBlobStore(_folder);

        await store.SetAsync("file-1|preview", Fill(1, 40));
        await store.SetAsync("file-1|original", Fill(2, 80));

        Assert.Equal(Fill(1, 40), await store.GetAsync("file-1|preview"));
        Assert.Equal(Fill(2, 80), await store.GetAsync("file-1|original"));
        Assert.Equal(120, await store.GetSizeAsync());
    }

    [Fact]
    public async Task RemoveAsync_DropsOnlyThatRecord()
    {
        using var store = new FileMediaBlobStore(_folder);
        await store.SetAsync("file-1|preview", Fill(1, 50));
        await store.SetAsync("file-2|preview", Fill(2, 70));

        await store.RemoveAsync("file-1|preview");

        Assert.Null(await store.GetAsync("file-1|preview"));
        Assert.Equal(Fill(2, 70), await store.GetAsync("file-2|preview"));
        Assert.Equal(70, await store.GetSizeAsync());
        Assert.Single(Directory.GetFiles(_folder, "*.bin"));
    }

    [Fact]
    public async Task ClearAsync_DropsEveryRecord()
    {
        using var store = new FileMediaBlobStore(_folder);
        await store.SetAsync("a|preview", Fill(1, 50));
        await store.SetAsync("b|preview", Fill(2, 70));

        await store.ClearAsync();

        Assert.Null(await store.GetAsync("a|preview"));
        Assert.Null(await store.GetAsync("b|preview"));
        Assert.Equal(0, await store.GetSizeAsync());
        Assert.Empty(Directory.GetFiles(_folder));
    }

    [Fact]
    public async Task Restart_RestoresTheIndexFromTheFolder()
    {
        using (var first = new FileMediaBlobStore(_folder))
        {
            await first.SetAsync("a|preview", Fill(1, 100));
            await first.SetAsync("b|preview", Fill(2, 150));
        }

        using var second = new FileMediaBlobStore(_folder);

        Assert.Equal(250, await second.GetSizeAsync());
        Assert.Equal(0, second.DiskReads);
        Assert.Equal(Fill(1, 100), await second.GetAsync("a|preview"));
        Assert.Equal(Fill(2, 150), await second.GetAsync("b|preview"));
    }

    [Fact]
    public async Task Budget_EvictsTheOldestWrite()
    {
        using var store = new FileMediaBlobStore(_folder, budgetBytes: 250);

        await store.SetAsync("a|preview", Fill(1, 100));
        await store.SetAsync("b|preview", Fill(2, 100));
        await store.SetAsync("c|preview", Fill(3, 100));

        Assert.Null(await store.GetAsync("a|preview"));
        Assert.Equal(Fill(2, 100), await store.GetAsync("b|preview"));
        Assert.Equal(Fill(3, 100), await store.GetAsync("c|preview"));
        Assert.Equal(200, await store.GetSizeAsync());
    }

    [Fact]
    public async Task Budget_CountsARewrittenRecordAsTheNewest()
    {
        using var store = new FileMediaBlobStore(_folder, budgetBytes: 250);

        await store.SetAsync("a|preview", Fill(1, 100));
        await store.SetAsync("b|preview", Fill(2, 100));
        await store.SetAsync("a|preview", Fill(1, 100));
        await store.SetAsync("c|preview", Fill(3, 100));

        Assert.Equal(Fill(1, 100), await store.GetAsync("a|preview"));
        Assert.Null(await store.GetAsync("b|preview"));
        Assert.Equal(Fill(3, 100), await store.GetAsync("c|preview"));
        Assert.Equal(200, await store.GetSizeAsync());
    }

    [Fact]
    public async Task Restart_EvictsFromTheOldestWrite()
    {
        var oldest = DateTime.UtcNow.AddHours(-3);
        var middle = DateTime.UtcNow.AddHours(-2);
        var newest = DateTime.UtcNow.AddHours(-1);

        using (var first = new FileMediaBlobStore(_folder, budgetBytes: 1000))
        {
            await first.SetAsync("a|preview", Fill(1, 100));
            await first.SetAsync("b|preview", Fill(2, 100));
            await first.SetAsync("c|preview", Fill(3, 100));
        }

        SetWriteTime(Fill(1, 100), oldest);
        SetWriteTime(Fill(2, 100), middle);
        SetWriteTime(Fill(3, 100), newest);

        using var second = new FileMediaBlobStore(_folder, budgetBytes: 250);
        await second.SetAsync("d|preview", Fill(4, 100));

        Assert.Null(await second.GetAsync("a|preview"));
        Assert.Null(await second.GetAsync("b|preview"));
        Assert.Equal(Fill(3, 100), await second.GetAsync("c|preview"));
        Assert.Equal(Fill(4, 100), await second.GetAsync("d|preview"));
        Assert.Equal(200, await second.GetSizeAsync());
    }

    [Fact]
    public async Task SetAsync_ConcurrentCallsOfOneKey_WriteTheDiskOnce()
    {
        using var store = new FileMediaBlobStore(_folder);
        // The index is ready, so every caller reaches the pending table without a suspension.
        _ = await store.GetSizeAsync();

        var bytes = Fill(7, 2 * 1024 * 1024);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        store.DiskAccessGate = () => gate.Task;
        using var arrived = new CountdownEvent(24);
        var failures = 0;

        var threads = StartTogether(24, _ =>
        {
            try
            {
                var call = store.SetAsync("shared|preview", bytes).AsTask();
                // The synchronous part of the call is over: this caller is waiting for the shared write.
                arrived.Signal();
                call.GetAwaiter().GetResult();
            }
            catch (Exception)
            {
                Interlocked.Increment(ref failures);
            }
        });

        Assert.True(arrived.Wait(TimeSpan.FromSeconds(10)), "the callers did not reach the store");
        gate.SetResult();
        JoinAll(threads);

        Assert.Equal(0, failures);
        Assert.Equal(1, store.DiskWrites);
        Assert.Single(Directory.GetFiles(_folder, "*.bin"));
        Assert.Empty(Directory.GetFiles(_folder, "*.tmp"));
        Assert.Equal(bytes, await store.GetAsync("shared|preview"));
    }

    [Fact]
    public async Task GetAsync_ConcurrentCallsOfOneKey_ReadTheDiskOnce()
    {
        using var store = new FileMediaBlobStore(_folder);
        var bytes = Fill(7, 2 * 1024 * 1024);
        await store.SetAsync("shared|preview", bytes);
        var before = store.DiskReads;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        store.DiskAccessGate = () => gate.Task;
        using var arrived = new CountdownEvent(24);
        var results = new byte[24][];

        var threads = StartTogether(results.Length, index =>
        {
            var call = store.GetAsync("shared|preview").AsTask();
            arrived.Signal();
            results[index] = call.GetAwaiter().GetResult()!;
        });

        Assert.True(arrived.Wait(TimeSpan.FromSeconds(10)), "the callers did not reach the store");
        gate.SetResult();
        JoinAll(threads);

        Assert.Equal(1, store.DiskReads - before);
        Assert.All(results, result => Assert.Equal(bytes, result));
    }

    [Fact]
    public async Task Restart_RemovesAbandonedTempFilesAndKeepsLiveOnes()
    {
        _ = Directory.CreateDirectory(_folder);
        var abandoned = Path.Combine(_folder, "abandoned.bin.0123" + ".tmp");
        var live = Path.Combine(_folder, "live.bin.4567" + ".tmp");
        await File.WriteAllBytesAsync(abandoned, Fill(1, 10));
        await File.WriteAllBytesAsync(live, Fill(2, 10));
        File.SetLastWriteTimeUtc(abandoned, DateTime.UtcNow - FileMediaBlobStore.OrphanedTempFileAge - TimeSpan.FromMinutes(1));

        using var store = new FileMediaBlobStore(_folder);

        Assert.Equal(0, await store.GetSizeAsync());
        Assert.False(File.Exists(abandoned));
        Assert.True(File.Exists(live));
    }

    [Fact]
    public async Task Restart_DropsEmptyRecordsAndIgnoresForeignFiles()
    {
        _ = Directory.CreateDirectory(_folder);
        var empty = Path.Combine(_folder, new string('a', 32) + ".bin");
        var foreign = Path.Combine(_folder, "notes.txt");
        var shortName = Path.Combine(_folder, "short.bin");
        await File.WriteAllBytesAsync(empty, []);
        await File.WriteAllBytesAsync(foreign, Fill(1, 10));
        await File.WriteAllBytesAsync(shortName, Fill(2, 10));

        using var store = new FileMediaBlobStore(_folder);

        Assert.Equal(0, await store.GetSizeAsync());
        Assert.False(File.Exists(empty));
        Assert.True(File.Exists(foreign));
        Assert.True(File.Exists(shortName));
    }

    [Fact]
    public async Task UnwritableFolder_DoesNotThrow()
    {
        _ = Directory.CreateDirectory(Path.GetDirectoryName(_folder)!);
        await File.WriteAllTextAsync(_folder, "this is a file, not a folder");
        using var store = new FileMediaBlobStore(Path.Combine(_folder, "cache"));

        await store.SetAsync("a|preview", Fill(1, 10));

        Assert.Null(await store.GetAsync("a|preview"));
        Assert.Equal(0, await store.GetSizeAsync());
        await store.RemoveAsync("a|preview");
        await store.ClearAsync();
    }

    [Fact]
    public async Task CancelledCall_Throws()
    {
        using var store = new FileMediaBlobStore(_folder);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.GetAsync("a|preview", source.Token).AsTask());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SetAsync("a|preview", Fill(1, 10), source.Token).AsTask());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.RemoveAsync("a|preview", source.Token).AsTask());
    }

    [Fact]
    public void AddKeelAvalonia_RegistersTheFileStoreAsASingleton()
    {
        var services = new ServiceCollection();
        _ = services.AddKeelAvalonia(typeof(FileMediaBlobStoreTests).Assembly);
        using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<IMediaBlobStore>();

        Assert.IsType<FileMediaBlobStore>(store);
        Assert.Same(store, provider.GetRequiredService<IMediaBlobStore>());
    }

    [Fact]
    public void AddKeelAvalonia_KeepsTheStoreOfTheApplication()
    {
        var services = new ServiceCollection();
        var own = new FileMediaBlobStore(_folder);
        services.AddSingleton<IMediaBlobStore>(own);

        _ = services.AddKeelAvalonia(typeof(FileMediaBlobStoreTests).Assembly);

        using var provider = services.BuildServiceProvider();

        Assert.Same(own, provider.GetRequiredService<IMediaBlobStore>());
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
        else if (File.Exists(_folder))
        {
            File.Delete(_folder);
        }
    }

    private static byte[] Fill(byte value, int length) => Enumerable.Repeat(value, length).ToArray();

    /// <summary>
    /// Starts the given number of threads released at the same moment. They are not joined here: a test waits
    /// for them to reach the store and only then opens the gate they are waiting on.
    /// </summary>
    private static Thread[] StartTogether(int count, Action<int> action)
    {
        var barrier = new Barrier(count);

        var threads = Enumerable.Range(0, count)
          .Select(index => new Thread(() =>
          {
              barrier.SignalAndWait();
              action(index);
          }))
          .ToArray();

        foreach (var thread in threads)
        {
            thread.Start();
        }

        return threads;
    }

    private static void JoinAll(Thread[] threads)
    {
        foreach (var thread in threads)
        {
            thread.Join();
        }
    }

    private void SetWriteTime(byte[] marker, DateTime writtenAt)
    {
        foreach (var path in Directory.EnumerateFiles(_folder, "*.bin"))
        {
            if (File.ReadAllBytes(path).AsSpan().SequenceEqual(marker))
            {
                File.SetLastWriteTimeUtc(path, writtenAt);
            }
        }
    }
}
