using System.Text.Json.Serialization;
using Keel.Abstractions;
using Keel.Services;

namespace Keel.Tests;

public class WebSettingsStoreTests : SettingsStoreBehaviorTests
{
    protected override IAppStorage CreateRawStorage() => new WebAppStorage(new WebStorageStub());

    protected override ISettingsStore CreateStore(
      IAppStorage storage,
      int schemaVersion,
      JsonSerializerContext? context) =>
      new WebSettingsStore(storage, context, schemaVersion);

    [Fact]
    public async Task StorageThatRefusesWrites_DoesNotThrow()
    {
        var store = new WebSettingsStore(new WebAppStorage(new WebStorageStub { RefusesWrites = true }));

        await store.SetAsync("ui", "dark");
        await store.RemoveAsync("ui");

        Assert.Null(await store.GetAsync<string>("ui"));
    }

    [Fact]
    public async Task Document_IsAnEntryOfTheApplicationDataRoot()
    {
        var web = new WebStorageStub();
        var store = new WebSettingsStore(new WebAppStorage(web));

        await store.SetAsync("ui", "dark");

        Assert.True(web.Items.ContainsKey("app/appdata/settings/ui.json"));
    }
}
