using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The media port: the core registers a no-op, so the service always resolves, and the port keeps nothing until
/// a head with a file system replaces it.
/// </summary>
public class MediaBlobStoreRegistrationTests
{
    [Fact]
    public void AddKeel_RegistersTheNoopStore()
    {
        var services = new ServiceCollection();
        _ = services.AddKeel(typeof(MediaBlobStoreRegistrationTests).Assembly);

        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IMediaBlobStore>();

        Assert.IsType<NoopMediaBlobStore>(store);
        Assert.False(store.IsSupported);
    }

    [Fact]
    public async Task NoopStore_KeepsNothing()
    {
        IMediaBlobStore store = new NoopMediaBlobStore();

        Assert.False(store.IsSupported);
        Assert.Null(await store.GetAsync("file|preview"));
        Assert.Equal(0, await store.GetSizeAsync());

        await store.SetAsync("file|preview", [1, 2, 3]);
        Assert.Null(await store.GetAsync("file|preview"));

        await store.RemoveAsync("file|preview");
        await store.ClearAsync();

        Assert.Equal(0, await store.GetSizeAsync());
    }

    [Fact]
    public async Task NoopStore_TryWrite_AnswersFalseBecauseNothingIsKept()
    {
        var store = new NoopMediaBlobStore();

        Assert.False(await store.TryWriteAsync("file|preview", [1, 2, 3]));
        Assert.Null(await store.GetAsync("file|preview"));
    }

    [Fact]
    public async Task NoopStore_CancelledCall_Throws()
    {
        var store = new NoopMediaBlobStore();
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.GetAsync("file|preview", source.Token).AsTask());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.SetAsync("file|preview", [1], source.Token).AsTask());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.TryWriteAsync("file|preview", [1], source.Token).AsTask());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => store.GetSizeAsync(source.Token).AsTask());
    }

    [Fact]
    public void AppRegisteredBeforeAddKeel_IsWhatAnswers()
    {
        var application = new ApplicationMediaStore();
        var services = new ServiceCollection();
        services.AddSingleton<IMediaBlobStore>(application);

        _ = services.AddKeel(typeof(MediaBlobStoreRegistrationTests).Assembly);

        using var provider = services.BuildServiceProvider();

        Assert.Same(application, provider.GetRequiredService<IMediaBlobStore>());
    }

    [Fact]
    public void AppRegisteredAfterAddKeel_IsWhatAnswers()
    {
        var application = new ApplicationMediaStore();
        var services = new ServiceCollection();

        _ = services.AddKeel(typeof(MediaBlobStoreRegistrationTests).Assembly);
        services.AddSingleton<IMediaBlobStore>(application);

        using var provider = services.BuildServiceProvider();

        Assert.Same(application, provider.GetRequiredService<IMediaBlobStore>());
    }
}
