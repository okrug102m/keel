using Keel.Abstractions;
using Keel.Models;
using Keel.Services;

namespace Keel.Tests;

public class WebAppStorageTests : AppStorageBehaviorTests
{
    protected override IAppStorage CreateStorage() => new WebAppStorage(new WebStorageStub());

    [Fact]
    public async Task Key_IsKeptUnderTheRootPrefix()
    {
        var store = new WebStorageStub();
        var storage = new WebAppStorage(store);

        await storage.WriteTextAsync(AppStorageRoot.AppData, "media/photo.txt", "pixels");
        await storage.WriteTextAsync(AppStorageRoot.Cache, "media/photo.txt", "cached");

        Assert.Equal("pixels", store.Items["app/appdata/media/photo.txt"]);
        Assert.Equal("cached", store.Items["app/cache/media/photo.txt"]);
    }

    [Fact]
    public async Task List_IgnoresForeignEntries()
    {
        var store = new WebStorageStub();
        var storage = new WebAppStorage(store);

        await store.SetAsync("foreign-key", "other script");
        await storage.WriteTextAsync(AppStorageRoot.Cache, "cached.txt", "text");
        await storage.WriteTextAsync(AppStorageRoot.AppData, "kept.txt", "text");

        Assert.Equal(["kept.txt"], await storage.ListAsync(AppStorageRoot.AppData));
    }

    [Fact]
    public async Task StorageThatRefusesWrites_AnswersFalseOnTryWrite()
    {
        // A full quota or a private window: the page refuses the entry, and the storage reports it.
        var storage = new WebAppStorage(new WebStorageStub { RefusesWrites = true });

        Assert.False(await storage.TryWriteAsync(AppStorageRoot.AppData, "one.txt", "text"));
    }

    [Fact]
    public async Task StorageThatRefusesWrites_AnswersAsNoValue()
    {
        var storage = new WebAppStorage(new WebStorageStub { RefusesWrites = true });

        await storage.WriteTextAsync(AppStorageRoot.AppData, "one.txt", "text");

        Assert.Null(await storage.ReadTextAsync(AppStorageRoot.AppData, "one.txt"));
        Assert.False(await storage.ExistsAsync(AppStorageRoot.AppData, "one.txt"));
        Assert.Empty(await storage.ListAsync(AppStorageRoot.AppData));
    }
}
