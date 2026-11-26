
namespace Keel.Tests;

public class FileAppStorageTests : AppStorageBehaviorTests
{
    protected override IAppStorage CreateStorage() => new FileAppStorage(NewFolder());

    [Fact]
    public async Task Write_CreatesMissingFolders()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "deep/nested/file.txt", "text");

        Assert.True(File.Exists(Path.Combine(folder, "deep", "nested", "file.txt")));
    }

    [Fact]
    public async Task Write_LeavesNoTemporaryFile()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "settings.json", "text");

        var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);

        Assert.Single(files);
        Assert.DoesNotContain(".keel-tmp-", files[0], StringComparison.Ordinal);
    }

    [Fact]
    public async Task WrittenFile_IsReadableOnlyByItsOwnerOnUnix()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "secret.txt", "text");

        var mode = File.GetUnixFileMode(Path.Combine(folder, "secret.txt"));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, mode);
    }

    [Fact]
    public async Task FolderThatIsAFile_DoesNotThrow()
    {
        var blocked = Path.Combine(NewFolder(), "blocking-file");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        await File.WriteAllTextAsync(blocked, "text");

        // The temporary folder is a file, so nothing can be written there: the call still completes.
        var storage = new FileAppStorage(NewFolder(), NewFolder(), blocked);

        await storage.WriteTextAsync(AppStorageRoot.Temporary, "one.txt", "text");

        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.Temporary, "one.txt"));
        Assert.False(await storage.ExistsAsync(AppStorageRoot.Temporary, "one.txt"));
        Assert.Empty(await storage.ListAsync(AppStorageRoot.Temporary));
    }

    [Fact]
    public async Task TryWrite_IntoFolderWithoutWriteAccess_AnswersFalse()
    {
        // A root process ignores the mode bits, and Windows has no such mode: the other test covers that case.
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            return;
        }

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        const UnixFileMode readOnly = UnixFileMode.UserRead | UnixFileMode.UserExecute;
        File.SetUnixFileMode(folder, readOnly);

        try
        {
            var storage = new FileAppStorage(folder);

            Assert.False(await storage.TryWriteAsync(AppStorageRoot.AppData, "one.txt", "text"));
            Assert.Null(await storage.ReadTextAsync(AppStorageRoot.AppData, "one.txt"));
        }
        finally
        {
            File.SetUnixFileMode(
              folder,
              UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    [Fact]
    public async Task TryWrite_OverAnExistingFile_AnswersTrueAndStoresTheNewText()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "settings.json", "first");

        Assert.True(await storage.TryWriteAsync(AppStorageRoot.AppData, "settings.json", "second"));
        Assert.Equal("second", await storage.ReadTextAsync(AppStorageRoot.AppData, "settings.json"));
    }

    [Fact]
    public async Task TryWrite_WhenTheTargetIsBlocked_AnswersFalse()
    {
        var blocked = Path.Combine(NewFolder(), "blocking-file");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        await File.WriteAllTextAsync(blocked, "text");

        // The temporary folder is a file, so nothing can be written there: a refusal is an answer, not an error.
        var storage = new FileAppStorage(NewFolder(), NewFolder(), blocked);

        Assert.False(await storage.TryWriteAsync(AppStorageRoot.Temporary, "one.txt", "text"));
    }

    [Fact]
    public async Task ReadDuringWrite_SeesAWholeDocument()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        var first = new string('a', 100_000);
        var second = new string('b', 100_000);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "big.txt", first);

        var writing = Task.Run(async () =>
        {
            for (var step = 0; step < 20; step++)
            {
                await storage.WriteTextAsync(AppStorageRoot.AppData, "big.txt", step % 2 == 0 ? second : first);
            }
        });

        try
        {
            for (var read = 0; read < 200; read++)
            {
                var text = await storage.ReadTextAsync(AppStorageRoot.AppData, "big.txt");

                Assert.NotNull(text);

                // The rename is the only change a reader can see: never the middle of a write.
                Assert.True(text == first || text == second, "A reader saw a partial document.");
            }
        }
        finally
        {
            try
            {
                await writing;
            }
            catch (IOException)
            {
                // The writer may lose its temporary file when the test has already failed; the assertion above
                // is the result the caller cares about.
            }
        }
    }

    [Fact]
    public async Task Read_RetriesWhileTheFileIsTemporarilyLocked()
    {
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");

        var storage = new FileAppStorage(folder);
        var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = storage.ReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();
        await Task.Delay(100);
        hold.Dispose();

        Assert.Equal("text", await read);
    }

    [Fact]
    public async Task Read_WhileTheFileIsBusyPastTheDeadline_Throws()
    {
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");

        var storage = new FileAppStorage(folder);
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var read = storage.ReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();

        await Task.Delay(TimeSpan.FromMilliseconds(5500));
        hold.Dispose();

        _ = await Assert.ThrowsAsync<IOException>(() => read);
    }

    [Fact]
    public async Task TryRead_WhileTheFileIsBusyPastTheDeadline_ReportsUnavailable()
    {
        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "locked.txt");
        await File.WriteAllTextAsync(path, "text");

        var storage = new FileAppStorage(folder);
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var read = storage.TryReadTextAsync(AppStorageRoot.AppData, "locked.txt").AsTask();

        await Task.Delay(TimeSpan.FromMilliseconds(5500));
        hold.Dispose();

        var result = await read;

        Assert.Equal(StorageReadStatus.Unavailable, result.Status);
        Assert.Null(result.Text);
    }

    [Fact]
    public async Task TryRead_MissingKey_ReportsMissing()
    {
        var storage = new FileAppStorage(NewFolder());

        var result = await storage.TryReadTextAsync(AppStorageRoot.AppData, "missing.txt");

        Assert.Equal(StorageReadStatus.Missing, result.Status);
        Assert.Null(result.Text);
    }

    [Fact]
    public async Task Read_WithoutPermission_ThrowsWithoutRetrying()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            return;
        }

        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(AppStorageRoot.AppData, "secret.txt", "text");
        var path = Path.Combine(folder, "secret.txt");
        File.SetUnixFileMode(path, UnixFileMode.None);

        try
        {
            _ = await Assert.ThrowsAsync<UnauthorizedAccessException>(
              () => storage.ReadTextAsync(AppStorageRoot.AppData, "secret.txt").AsTask());
        }
        finally
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }
    }

    [Fact]
    public async Task LargeText_IsReadBackComplete()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);
        var text = new string('ж', 200_000);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "large.txt", text);

        Assert.Equal(text, await storage.ReadTextAsync(AppStorageRoot.AppData, "large.txt"));
    }

    [Fact]
    public async Task MissingFolders_ReadAsNullAndListAsEmpty()
    {
        var folder = NewFolder();
        var storage = new FileAppStorage(folder);

        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.Cache, "one.txt"));
        Assert.Empty(await storage.ListAsync(AppStorageRoot.Cache));
        Assert.False(Directory.Exists(folder));
    }

    [Fact]
    public void CreateDefault_UsesTheApplicationNameUnderEachPlatformFolder()
    {
        var storage = FileAppStorage.CreateDefault("KeelProbe");

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(appData))
        {
            appData = Path.GetTempPath();
        }

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var cache = string.IsNullOrEmpty(local)
          ? Path.Combine(appData, "KeelProbe", "Cache")
          : Path.Combine(local, "KeelProbe", "Cache");

        Assert.Equal(Path.GetFullPath(Path.Combine(appData, "KeelProbe")), storage.AppDataFolder);
        Assert.Equal(Path.GetFullPath(cache), storage.CacheFolder);
        Assert.Equal(
          Path.GetFullPath(Path.Combine(Path.GetTempPath(), "KeelProbe", "Temporary")),
          storage.TemporaryFolder);
    }

    [Fact]
    public void CreateDefault_TwoNames_DoNotShareAFolder()
    {
        var first = FileAppStorage.CreateDefault("KeelOne");
        var second = FileAppStorage.CreateDefault("KeelTwo");

        Assert.NotEqual(first.AppDataFolder, second.AppDataFolder);
        Assert.NotEqual(first.CacheFolder, second.CacheFolder);
        Assert.NotEqual(first.TemporaryFolder, second.TemporaryFolder);
    }

    [Fact]
    public void CreateDefault_InvalidName_Throws()
    {
        var exception = Assert.Throws<ArgumentException>(() => FileAppStorage.CreateDefault("bad/name"));

        Assert.Contains("application name", exception.Message, StringComparison.OrdinalIgnoreCase);
    }
}
