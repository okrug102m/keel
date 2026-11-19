using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The media port on the heads without a folder: the core registers a no-op, so the service always resolves, and
/// the web head keeps that no-op while a registration of the application survives <c>AddKeelWeb</c>.
/// </summary>
public class MediaBlobStoreRegistrationTests
{
    private static (ServiceCollection Services, IReadOnlyList<Type> Types) CoreServices()
    {
        var services = new ServiceCollection();
        var types = services.AddKeel(typeof(MediaBlobStoreRegistrationTests).Assembly);

        return (services, types);
    }

    [Fact]
    public void AddKeel_RegistersTheNoopStore()
    {
        var (services, _) = CoreServices();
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
    public void WebContainer_ResolvesThePortWithoutACache()
    {
        var (services, _) = CoreServices();

        // The same call AddKeelWeb makes: the no-op of the core and the file store of the desktop package are
        // Keel's own registrations, everything else belongs to the application.
        WebMediaBlobStoreRegistration.ReplaceKeelStore(
          services,
          typeof(NoopMediaBlobStore),
          typeof(ProbeMediaBlobStore));

        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IMediaBlobStore>();

        Assert.IsType<NoopMediaBlobStore>(store);
        Assert.False(store.IsSupported);
        Assert.Same(store, provider.GetRequiredService<IMediaBlobStore>());
    }

    [Fact]
    public void WebContainer_ReplacesTheStoreOfTheDesktopPackage()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMediaBlobStore, ProbeMediaBlobStore>();

        WebMediaBlobStoreRegistration.ReplaceKeelStore(
          services,
          typeof(NoopMediaBlobStore),
          typeof(ProbeMediaBlobStore));

        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopMediaBlobStore>(provider.GetRequiredService<IMediaBlobStore>());
    }

    [Fact]
    public void WebContainer_KeepsTheRegistrationOfTheApplication()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IMediaBlobStore, ApplicationMediaBlobStore>();

        var types = services.AddKeel(typeof(MediaBlobStoreRegistrationTests).Assembly);
        Assert.NotEmpty(types);

        WebMediaBlobStoreRegistration.ReplaceKeelStore(
          services,
          typeof(NoopMediaBlobStore),
          typeof(ProbeMediaBlobStore));

        using var provider = services.BuildServiceProvider();

        Assert.IsType<ApplicationMediaBlobStore>(provider.GetRequiredService<IMediaBlobStore>());
    }

    [Fact]
    public void EmptyContainer_GetsTheStub()
    {
        var services = new ServiceCollection();

        WebMediaBlobStoreRegistration.ReplaceKeelStore(services, typeof(NoopMediaBlobStore));

        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopMediaBlobStore>(provider.GetRequiredService<IMediaBlobStore>());
    }

    /// <summary>
    /// A stand-in for the file store of the desktop package: the registration code decides by the implementation
    /// type, and a test needs a type it can name.
    /// </summary>
    private class ProbeMediaBlobStore : IMediaBlobStore
    {
        private readonly Dictionary<string, byte[]> _items = new(StringComparer.Ordinal);

        public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default) =>
          ValueTask.FromResult<byte[]?>(_items.TryGetValue(key, out var bytes) ? bytes : null);

        public ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default)
        {
            _items[key] = bytes;

            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            _ = _items.Remove(key);

            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync(CancellationToken cancellationToken = default)
        {
            _items.Clear();

            return ValueTask.CompletedTask;
        }

        public ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default) =>
          ValueTask.FromResult((long)_items.Values.Sum(bytes => bytes.Length));
    }

    /// <summary>A cache the application registered itself; the web head must leave it in place.</summary>
    private sealed class ApplicationMediaBlobStore : ProbeMediaBlobStore
    {
    }
}
