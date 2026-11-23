using Keel.Abstractions;

using Keel.Models;

namespace Keel.Tests;

/// <summary>
/// A head written before the “did it save” members existed keeps working: the default implementation of
/// <see cref="IAppStorage.TryWriteAsync"/>, <see cref="ISecureStore.TrySetAsync"/> and
/// <see cref="IMediaBlobStore.TryWriteAsync"/> calls the old member and answers <c>true</c>, and
/// <see cref="IMediaBlobStore.IsSupported"/> answers <c>true</c>, so the additions break neither a third-party
/// implementation nor a call site.
/// </summary>
public class TryWriteDefaultsTests
{
    [Fact]
    public async Task StorageWrittenBeforeTheTryMember_AnswersTrue()
    {
        IAppStorage storage = new LegacyStorage();

        Assert.True(await storage.TryWriteAsync(AppStorageRoot.AppData, "kept.txt", "text"));
        Assert.Equal("text", await storage.ReadTextAsync(AppStorageRoot.AppData, "kept.txt"));
    }

    [Fact]
    public async Task StoreWrittenBeforeTheTryMember_AnswersTrue()
    {
        ISecureStore store = new LegacySecureStore();

        Assert.True(await store.TrySetAsync("session", "token"));
        Assert.Equal("token", await store.GetAsync("session"));
    }

    [Fact]
    public async Task MediaStoreWrittenBeforeTheMembers_KeepsTheDefaults()
    {
        IMediaBlobStore store = new LegacyMediaBlobStore();

        Assert.True(store.IsSupported);
        Assert.True(await store.TryWriteAsync("file|preview", [1, 2]));
        Assert.Equal([1, 2], await store.GetAsync("file|preview"));
    }

    /// <summary>Storage of a head built against the version without <see cref="IAppStorage.TryWriteAsync"/>.</summary>
    private sealed class LegacyStorage : IAppStorage
    {
        private readonly Dictionary<string, string> _items = new(StringComparer.Ordinal);

        public ValueTask<string?> ReadTextAsync(
          AppStorageRoot root,
          string key,
          CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new ValueTask<string?>(_items.TryGetValue(KeyFor(root, key), out var text) ? text : null);
        }

        public ValueTask WriteTextAsync(
          AppStorageRoot root,
          string key,
          string text,
          CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items[KeyFor(root, key)] = text;

            return ValueTask.CompletedTask;
        }

        public ValueTask<bool> ExistsAsync(
          AppStorageRoot root,
          string key,
          CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new ValueTask<bool>(_items.ContainsKey(KeyFor(root, key)));
        }

        public ValueTask<bool> DeleteAsync(
          AppStorageRoot root,
          string key,
          CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new ValueTask<bool>(_items.Remove(KeyFor(root, key)));
        }

        public ValueTask<IReadOnlyList<string>> ListAsync(
          AppStorageRoot root,
          string? prefix = null,
          CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new ValueTask<IReadOnlyList<string>>([]);
        }

        private static string KeyFor(AppStorageRoot root, string key) => root + "/" + key;
    }

    /// <summary>Store of a head built against the version without <see cref="ISecureStore.TrySetAsync"/>.</summary>
    private sealed class LegacySecureStore : ISecureStore
    {
        private readonly Dictionary<string, string> _secrets = new(StringComparer.Ordinal);

        public bool IsSupported => true;

        public ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return new ValueTask<string?>(_secrets.TryGetValue(key, out var secret) ? secret : null);
        }

        public ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _secrets[key] = value;

            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = _secrets.Remove(key);

            return ValueTask.CompletedTask;
        }
    }

    /// <summary>
    /// Byte cache of a head built against the version without <see cref="IMediaBlobStore.IsSupported"/> and
    /// <see cref="IMediaBlobStore.TryWriteAsync"/>.
    /// </summary>
    private sealed class LegacyMediaBlobStore : IMediaBlobStore
    {
        private readonly Dictionary<string, byte[]> _items = new(StringComparer.Ordinal);

        public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return ValueTask.FromResult<byte[]?>(_items.TryGetValue(key, out var bytes) ? bytes : null);
        }

        public ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items[key] = bytes;

            return ValueTask.CompletedTask;
        }

        public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = _items.Remove(key);

            return ValueTask.CompletedTask;
        }

        public ValueTask ClearAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _items.Clear();

            return ValueTask.CompletedTask;
        }

        public ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return ValueTask.FromResult((long)_items.Values.Sum(bytes => bytes.Length));
        }
    }
}
