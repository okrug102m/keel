namespace Keel.Avalonia.Tests;

/// <summary>
/// The file storage contract at the points a mutation can silently flip: argument validation, cancellation
/// always raising, a temporary file never surviving a cancelled or refused write, an existing key being
/// overwritten atomically and the read deadline bounding the retries of a locked file. The behavioral
/// coverage of the happy paths lives in the core tests; these tests pin the branches instead.
/// </summary>
public class FileAppStorageMutationTests : IDisposable
{
    private readonly List<string> _folders = [];

    public void Dispose()
    {
        foreach (var folder in _folders)
        {
            try
            {
                if (Directory.Exists(folder))
                {
                    Directory.Delete(folder, recursive: true);
                }
            }
            catch (IOException)
            {
                // A stream the test forgot to release: the temporary folder of the machine absorbs the rest.
            }
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Constructor_RejectsEmptyFolders()
    {
        // Null is an ArgumentNullException and an empty or whitespace one an ArgumentException; both are
        // argument failures, and removing the check is what must not pass.
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage(null!));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage(string.Empty));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage("  "));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage(null!, "cache", "temporary"));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage("data", null!, "temporary"));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage("data", "cache", null!));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage("data", string.Empty, "temporary"));
        Assert.ThrowsAny<ArgumentException>(() => new FileAppStorage("data", "cache", string.Empty));
    }

    [Fact]
    public void SingleFolderConstructor_PutsTheCacheAndTemporaryFoldersInside()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        // The sandboxed shape: one folder for everything, the other two as its named subfolders.
        Assert.Equal(Path.GetFullPath(Path.Combine(folder, "Cache")), storage.CacheFolder);
        Assert.Equal(Path.GetFullPath(Path.Combine(folder, "Temporary")), storage.TemporaryFolder);
    }

    [Fact]
    public void CreateDefault_NamesEveryFolderAfterTheApplication()
    {
        var storage = FileAppStorage.CreateDefault("KeelMutationProbe");

        Assert.Contains("KeelMutationProbe", storage.AppDataFolder, StringComparison.Ordinal);
        Assert.Contains("KeelMutationProbe", storage.CacheFolder, StringComparison.Ordinal);
        Assert.EndsWith("Cache", storage.CacheFolder, StringComparison.Ordinal);
        Assert.Contains("KeelMutationProbe", storage.TemporaryFolder, StringComparison.Ordinal);
        Assert.EndsWith("Temporary", storage.TemporaryFolder, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TryWrite_RejectsANullText()
    {
        var storage = new FileAppStorage(NewFolder());

        _ = await Assert.ThrowsAsync<ArgumentNullException>(() =>
          storage.TryWriteAsync(AppStorageRoot.AppData, "one.txt", null!).AsTask());
    }

    [Fact]
    public async Task Write_WithAnAlreadyCancelledToken_ThrowsWithoutWriting()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.TryWriteAsync(AppStorageRoot.AppData, "one.txt", "text", new CancellationToken(canceled: true)).AsTask());

        // Cancellation is checked before anything touches the disk.
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public async Task Read_WithAnAlreadyCancelledToken_Throws()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text");

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.ReadTextAsync(AppStorageRoot.AppData, "one.txt", new CancellationToken(canceled: true)).AsTask());
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.TryReadTextAsync(AppStorageRoot.AppData, "one.txt", new CancellationToken(canceled: true)).AsTask());
    }

    [Fact]
    public async Task ExistsAndDelete_WithAnAlreadyCancelledToken_Throw()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text");

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.ExistsAsync(AppStorageRoot.AppData, "one.txt", new CancellationToken(canceled: true)).AsTask());
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.DeleteAsync(AppStorageRoot.AppData, "one.txt", new CancellationToken(canceled: true)).AsTask());

        // The cancelled delete must not have run: the file is still there.
        Assert.True(File.Exists(Path.Combine(folder, "one.txt")));
    }

    [Fact]
    public async Task Delete_AnswersTrueOnlyWhenTheFileExisted()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text");

        Assert.True(await storage.DeleteAsync(AppStorageRoot.AppData, "one.txt"));
        Assert.False(await storage.DeleteAsync(AppStorageRoot.AppData, "one.txt"));
    }

    [Fact]
    public async Task Write_OverAnExistingKey_ReplacesTheText()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "settings.json", "first");

        // The rename over the target is what makes the write atomic; refusing to overwrite breaks it.
        Assert.True(await storage.TryWriteAsync(AppStorageRoot.AppData, "settings.json", "second"));
        Assert.Equal("second", await storage.ReadTextAsync(AppStorageRoot.AppData, "settings.json"));
    }

    [Fact]
    public async Task Write_LeavesNoTemporaryFileBehind()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "settings.json", "text");

        var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);

        var file = Assert.Single(files);
        Assert.DoesNotContain(".keel-tmp-", file, StringComparison.Ordinal);
    }

    [Fact]
    public async Task CancelledWrite_LeavesNoTemporaryFileBehind()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
          storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text", cancellation.Token).AsTask());

        // Cancellation is not an IOException, but it must not leave a temporary file behind either.
        AssertNoTemporaryFiles(folder);
    }

    [Fact]
    public async Task Write_CancelledInTheMiddle_LeavesNoTemporaryFileBehind()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        // A write big enough to still be in flight when the token fires: whatever point the cancellation
        // hits, the temporary file of the interrupted attempt must not survive.
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(20));
        var text = new string('x', 50_000_000);

        try
        {
            await storage.WriteTextAsync(AppStorageRoot.AppData, "large.txt", text, cancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }

        AssertNoTemporaryFiles(folder);
    }

    [Fact]
    public async Task RefusedWrite_LeavesNoTemporaryFileBehind()
    {
        var blocked = Path.Combine(NewFolder(), "blocking-file");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        await File.WriteAllTextAsync(blocked, "text");

        // The temporary root is a file: nothing can be written there, and the answer must be a refusal.
        var storage = new FileAppStorage(NewFolder(), NewFolder(), blocked);

        Assert.False(await storage.TryWriteAsync(AppStorageRoot.Temporary, "one.txt", "text"));

        var parent = Path.GetDirectoryName(blocked)!;
        AssertNoTemporaryFiles(parent);
    }

    [Fact]
    public async Task MissingKey_ReadsAsNull_Immediately()
    {
        using var clock = StorageClock.Install();
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var storage = new FileAppStorage(folder);

        var read = storage.ReadTextAsync(AppStorageRoot.AppData, "missing.txt").AsTask();

        // A key that never appeared must not pay for the write window at all.
        Assert.True(read.IsCompleted, "A missing key waited for the read deadline.");
        Assert.Null(await read);
    }

    [Fact]
    public async Task MissingKey_InAMissingFolder_ReadsAsNull()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        // The folder does not exist at all: the answer is a miss, never a failure.
        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.AppData, "deep/nested/missing.txt"));
        Assert.Equal(
          StorageReadStatus.Missing,
          (await storage.TryReadTextAsync(AppStorageRoot.AppData, "deep/nested/missing.txt")).Status);
    }

    [Fact]
    public async Task Read_WaitsForALockedFile_AndSucceedsWhenItIsReleased()
    {
        using var clock = StorageClock.Install();
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");
        var storage = new FileAppStorage(folder);
        FileStream? hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        try
        {
            var read = storage.ReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();
            Assert.False(read.IsCompleted, "The first open must fail while the file is locked.");

            hold.Dispose();
            hold = null;
            clock.Advance(TimeSpan.FromMilliseconds(50));

            Assert.Equal("text", await read.WaitAsync(TimeSpan.FromSeconds(5)));
        }
        finally
        {
            hold?.Dispose();
        }
    }

    [Fact]
    public async Task Read_OfAFileLockedPastTheDeadline_Throws()
    {
        using var clock = StorageClock.Install();
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");
        var storage = new FileAppStorage(folder);
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = storage.ReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();

        Assert.False(read.IsCompleted, "The read must wait for a retry while the file is locked.");

        // Exactly at the deadline the retries stop: one millisecond less is still a retry, so the boundary
        // is what pins the comparison of the deadline check.
        clock.Advance(TimeSpan.FromSeconds(5));

        _ = await Assert.ThrowsAsync<IOException>(() => read.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task TryRead_OfAFileLockedPastTheDeadline_ReportsUnavailable()
    {
        using var clock = StorageClock.Install();
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");
        var storage = new FileAppStorage(folder);
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = storage.TryReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();

        Assert.False(read.IsCompleted, "The read must wait for a retry while the file is locked.");
        clock.Advance(TimeSpan.FromSeconds(5));

        var result = await read.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal(StorageReadStatus.Unavailable, result.Status);
        Assert.Null(result.Text);
    }

    [Fact]
    public async Task ListAsync_OfAMissingRoot_IsEmpty()
    {
        var storage = new FileAppStorage(NewFolder());

        Assert.Empty(await storage.ListAsync(AppStorageRoot.Cache));
    }

    private string NewFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "keel-mutation-" + Guid.NewGuid().ToString("N"));
        _folders.Add(folder);

        return folder;
    }

    private static void AssertNoTemporaryFiles(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return;
        }

        var orphans = Directory
          .GetFiles(folder, "*", SearchOption.AllDirectories)
          .Where(path => Path.GetFileName(path).Contains(".keel-tmp-", StringComparison.Ordinal))
          .ToArray();

        Assert.Empty(orphans);
    }

    /// <summary>
    /// Manual clock installed over <see cref="KeelRuntime.TimeProvider"/> for one test: the retry loop of the
    /// storage waits on it, so a test can cross the five-second deadline without sleeping. Restores the system
    /// clock on dispose.
    /// </summary>
    private sealed class StorageClock : IDisposable
    {
        private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        private readonly TimeProvider _previous;
        private readonly List<TimerEntry> _timers = [];
        private DateTimeOffset _now = Start;

        private StorageClock(TimeProvider previous) => _previous = previous;

        public static StorageClock Install()
        {
            var clock = new StorageClock(KeelRuntime.TimeProvider);
            KeelRuntime.TimeProvider = new ClockProvider(clock);

            return clock;
        }

        public void Dispose() => KeelRuntime.TimeProvider = _previous;

        public void Advance(TimeSpan by)
        {
            _now += by;

            foreach (var timer in _timers.ToArray())
            {
                timer.FireDue(_now);
            }
        }

        private void Register(TimerEntry timer) => _timers.Add(timer);

        private DateTimeOffset Now() => _now;

        private sealed class ClockProvider(StorageClock clock) : TimeProvider
        {
            public override DateTimeOffset GetUtcNow() => clock.Now();

            public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
            {
                var timer = new TimerEntry(clock, callback, state);
                clock.Register(timer);
                timer.Change(dueTime, period);

                return timer;
            }
        }

        private sealed class TimerEntry(StorageClock owner, TimerCallback callback, object? state) : ITimer
        {
            private DateTimeOffset? _due;
            private TimeSpan _period = Timeout.InfiniteTimeSpan;
            private bool _disposed;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                _period = period;
                _due = dueTime == Timeout.InfiniteTimeSpan ? null : owner.Now() + dueTime;

                return true;
            }

            public void Dispose() => _disposed = true;

            public ValueTask DisposeAsync()
            {
                Dispose();

                return default;
            }

            public void FireDue(DateTimeOffset now)
            {
                while (!_disposed && _due is { } due && due <= now)
                {
                    _due = _period > TimeSpan.Zero && _period != Timeout.InfiniteTimeSpan ? due + _period : null;
                    callback(state);
                }
            }
        }
    }
}
