using System.Text.Json.Serialization;
using Keel.Abstractions;
using Keel.Services;

namespace Keel.Tests;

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
}
