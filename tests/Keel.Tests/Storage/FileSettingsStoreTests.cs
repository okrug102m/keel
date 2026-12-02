using System.Text.Json.Serialization;

namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
public class FileSettingsStoreTests : SettingsStoreBehaviorTests
{
    protected override IAppStorage CreateRawStorage() => new FileAppStorage(NewFolder());

    protected override ISettingsStore CreateStore(
      IAppStorage storage,
      int schemaVersion,
      JsonSerializerContext? context) =>
      new FileSettingsStore(storage, context, schemaVersion);

    [Fact]
    public async Task FolderThatIsAFile_DoesNotThrow()
    {
        var blocked = Path.Combine(NewFolder(), "blocking-file");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(blocked)!);
        await File.WriteAllTextAsync(blocked, "text");

        var storage = new FileAppStorage(NewFolder(), NewFolder(), blocked);
        var store = new FileSettingsStore(storage);

        await store.SetAsync("ui", "dark");
        await store.RemoveAsync("ui");

        Assert.Null(await store.GetAsync<string>("ui"));
    }

    [Fact]
    public async Task Document_LandsInTheApplicationDataFolder()
    {
        var folder = NewFolder();
        var store = new FileSettingsStore(new FileAppStorage(folder));

        await store.SetAsync("ui", "dark");

        Assert.True(File.Exists(Path.Combine(folder, "settings", "ui.json")));
    }

    [Fact]
    public async Task UnavailableDocument_ReadsAsDefaultAndReportsOnce()
    {
        var time = new ManualTimeProvider();
        var errors = new List<Exception>();
        using var runtime = RuntimeScope.With(timeProvider: time, unhandledError: errors.Add);

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(
          AppStorageRoot.AppData,
          "settings/ui.json",
          "{\"schema\":1,\"value\":{\"Theme\":\"dark\",\"Scale\":100,\"Recent\":null}}");

        var store = new FileSettingsStore(storage, TestSettingsContext.Default);
        var path = Path.Combine(folder, "settings", "ui.json");
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = store.GetAsync<TestSettings>("ui").AsTask();
        Assert.False(read.IsCompleted, "The read must wait for a retry while the file is locked.");
        time.Advance(TimeSpan.FromSeconds(6));

        Assert.Null(await read);
        Assert.Single(errors);
        Assert.IsType<IOException>(errors[0]);
    }

    [Fact]
    public async Task UnavailableDocument_WithThrowingHandler_StillReadsAsDefault()
    {
        var time = new ManualTimeProvider();
        using var runtime = RuntimeScope.With(
          timeProvider: time,
          unhandledError: _ => throw new InvalidOperationException("The application sink failed."));

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var storage = new FileAppStorage(folder);
        await storage.WriteTextAsync(
          AppStorageRoot.AppData,
          "settings/ui.json",
          "{\"schema\":1,\"value\":{\"Theme\":\"dark\",\"Scale\":100,\"Recent\":null}}");

        var store = new FileSettingsStore(storage, TestSettingsContext.Default);
        var path = Path.Combine(folder, "settings", "ui.json");
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = store.GetAsync<TestSettings>("ui").AsTask();
        time.Advance(TimeSpan.FromSeconds(6));

        Assert.Null(await read);
    }

    [Fact]
    public async Task MissingDocument_ReadsAsDefaultWithoutReporting()
    {
        var errors = new List<Exception>();
        using var runtime = RuntimeScope.With(unhandledError: errors.Add);

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var store = new FileSettingsStore(new FileAppStorage(folder));

        Assert.Null(await store.GetAsync<TestSettings>("never-written"));
        Assert.Empty(errors);
    }
}
