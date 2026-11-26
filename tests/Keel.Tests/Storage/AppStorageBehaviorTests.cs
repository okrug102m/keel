

namespace Keel.Tests;

/// <summary>
/// Behavior every <see cref="IAppStorage"/> has to show. The file and the web implementations are different
/// only in where the bytes land, so they run the same tests.
/// </summary>
public abstract class AppStorageBehaviorTests : IDisposable
{
    private readonly List<string> _folders = [];

    /// <summary>Creates a storage with its own empty place to keep files.</summary>
    /// <returns>Storage under test.</returns>
    protected abstract IAppStorage CreateStorage();

    /// <summary>Makes a folder path for this test; the folder itself is not created.</summary>
    /// <returns>Path under the temporary folder of the machine.</returns>
    protected string NewFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "keel-storage-" + Guid.NewGuid().ToString("N"));
        _folders.Add(folder);

        return folder;
    }

    [Fact]
    public async Task MissingKey_ReadsAsNull()
    {
        var storage = CreateStorage();

        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.AppData, "missing.txt"));
    }

    [Fact]
    public async Task MissingKey_DoesNotExist()
    {
        var storage = CreateStorage();

        Assert.False(await storage.ExistsAsync(AppStorageRoot.AppData, "missing.txt"));
    }

    [Fact]
    public async Task MissingKey_TryReadReportsMissing()
    {
        var storage = CreateStorage();

        var result = await storage.TryReadTextAsync(AppStorageRoot.AppData, "missing.txt");

        Assert.Equal(StorageReadStatus.Missing, result.Status);
        Assert.Null(result.Text);
    }

    [Fact]
    public async Task WrittenText_TryReadReportsFound()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "try-read.txt", "text");

        var result = await storage.TryReadTextAsync(AppStorageRoot.AppData, "try-read.txt");

        Assert.Equal(StorageReadStatus.Found, result.Status);
        Assert.Equal("text", result.Text);
    }

    [Fact]
    public async Task WrittenText_IsReadBack()
    {
        var storage = CreateStorage();
        var text = "Привет, Keel!\nsecond line\n";

        await storage.WriteTextAsync(AppStorageRoot.AppData, "hello.txt", text);

        Assert.Equal(text, await storage.ReadTextAsync(AppStorageRoot.AppData, "hello.txt"));
    }

    [Fact]
    public async Task Write_ReplacesPreviousText()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "hello.txt", "first");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "hello.txt", "second");

        Assert.Equal("second", await storage.ReadTextAsync(AppStorageRoot.AppData, "hello.txt"));
    }

    [Fact]
    public async Task TryWrite_AnswersTrueForASavedText()
    {
        var storage = CreateStorage();

        Assert.True(await storage.TryWriteAsync(AppStorageRoot.AppData, "kept.txt", "text"));
        Assert.Equal("text", await storage.ReadTextAsync(AppStorageRoot.AppData, "kept.txt"));
    }

    [Fact]
    public async Task Roots_DoNotShareKeys()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "same.txt", "kept");
        await storage.WriteTextAsync(AppStorageRoot.Cache, "same.txt", "cached");
        await storage.WriteTextAsync(AppStorageRoot.Temporary, "same.txt", "temporary");

        Assert.Equal("kept", await storage.ReadTextAsync(AppStorageRoot.AppData, "same.txt"));
        Assert.Equal("cached", await storage.ReadTextAsync(AppStorageRoot.Cache, "same.txt"));
        Assert.Equal("temporary", await storage.ReadTextAsync(AppStorageRoot.Temporary, "same.txt"));
    }

    [Fact]
    public async Task Exists_ReflectsWriteAndDelete()
    {
        var storage = CreateStorage();

        Assert.False(await storage.ExistsAsync(AppStorageRoot.AppData, "one.txt"));

        await storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text");
        Assert.True(await storage.ExistsAsync(AppStorageRoot.AppData, "one.txt"));

        Assert.True(await storage.DeleteAsync(AppStorageRoot.AppData, "one.txt"));
        Assert.False(await storage.ExistsAsync(AppStorageRoot.AppData, "one.txt"));
        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.AppData, "one.txt"));
    }

    [Fact]
    public async Task Delete_MissingKey_IsFalse()
    {
        var storage = CreateStorage();

        Assert.False(await storage.DeleteAsync(AppStorageRoot.AppData, "never-written.txt"));
    }

    [Fact]
    public async Task KeyWithNestedPath_IsReadBack()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/2026/11/photo.txt", "pixels");
        await storage.WriteTextAsync(AppStorageRoot.Cache, "media/2026/11/photo.txt", "cache");

        Assert.Equal("pixels", await storage.ReadTextAsync(AppStorageRoot.AppData, "media/2026/11/photo.txt"));
        Assert.Equal("cache", await storage.ReadTextAsync(AppStorageRoot.Cache, "media/2026/11/photo.txt"));
    }

    [Fact]
    public async Task List_ReturnsSortedKeysOfTheRoot()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "notes.txt", "text");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/2.txt", "text");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/1.txt", "text");

        var keys = await storage.ListAsync(AppStorageRoot.AppData);

        Assert.Equal(["media/1.txt", "media/2.txt", "notes.txt"], keys);
    }

    [Fact]
    public async Task List_WithPrefix_ReturnsMatchingKeys()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/1.txt", "text");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/nested/2.txt", "text");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "notes.txt", "text");

        var keys = await storage.ListAsync(AppStorageRoot.AppData, "media/");

        Assert.Equal(["media/1.txt", "media/nested/2.txt"], keys);
    }

    [Fact]
    public async Task List_OfEmptyRoot_IsEmpty()
    {
        var storage = CreateStorage();

        Assert.Empty(await storage.ListAsync(AppStorageRoot.Temporary));
    }

    [Fact]
    public async Task List_DoesNotShowKeysOfAnotherRoot()
    {
        var storage = CreateStorage();

        await storage.WriteTextAsync(AppStorageRoot.Cache, "only-cache.txt", "text");

        Assert.Empty(await storage.ListAsync(AppStorageRoot.AppData));
    }

    [Theory]
    [InlineData("../escape.txt")]
    [InlineData("media/../../escape.txt")]
    [InlineData("media//broken.txt")]
    public async Task KeyLeavingTheRoot_Throws(string key)
    {
        var storage = CreateStorage();

        _ = await Assert.ThrowsAsync<ArgumentException>(
          () => storage.WriteTextAsync(AppStorageRoot.AppData, key, "text").AsTask());
    }

    [Theory]
    [InlineData("/absolute.txt")]
    [InlineData(@"\absolute.txt")]
    [InlineData("C:/drive.txt")]
    public async Task RootedKey_Throws(string key)
    {
        var storage = CreateStorage();

        _ = await Assert.ThrowsAsync<ArgumentException>(
          () => storage.ReadTextAsync(AppStorageRoot.AppData, key).AsTask());
    }

    [Fact]
    public async Task CancelledCall_Throws()
    {
        var storage = CreateStorage();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => storage.ReadTextAsync(AppStorageRoot.AppData, "any.txt", cancellation.Token).AsTask());
    }

    public void Dispose()
    {
        GC.SuppressFinalize(this);

        foreach (var folder in _folders)
        {
            if (!Directory.Exists(folder))
            {
                continue;
            }

            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
                // A failed assertion can leave a writer holding a temporary file; the test result is already
                // known and the folder lives under the temporary directory.
            }
        }
    }
}
