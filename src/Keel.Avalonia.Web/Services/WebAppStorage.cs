using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IAppStorage"/> over <see cref="IWebStorage"/>: a key becomes an entry of localStorage under
/// <c>app/</c> and the name of the root, so a page keeps the same files a desktop keeps in folders.
/// </summary>
/// <remarks>
/// A page has no folders, so the three roots are three prefixes of the same key-value store. A browser in a
/// private window may refuse to store anything: reading then answers <c>null</c> and a write is lost, exactly as
/// with a read-only folder — <see cref="TryWriteAsync"/> is what tells the caller that nothing was kept.
/// </remarks>
public sealed class WebAppStorage : IAppStorage, IKeelDefault
{
    private const string KeyPrefix = "app/";

    private readonly IWebStorage _storage;

    /// <summary>Creates the storage over the key-value store of the page.</summary>
    /// <param name="storage">Key-value store of the page.</param>
    public WebAppStorage(IWebStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);

        _storage = storage;
    }

    /// <inheritdoc />
    public ValueTask<string?> ReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default) =>
      _storage.GetAsync(StorageKey(root, key), cancellationToken);

    /// <inheritdoc />
    public async ValueTask WriteTextAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default)
    {
        _ = await TryWriteAsync(root, key, text, cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public ValueTask<bool> TryWriteAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        return _storage.TrySetAsync(StorageKey(root, key), text, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask<bool> ExistsAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        var value = await _storage.GetAsync(StorageKey(root, key), cancellationToken).ConfigureAwait(true);

        return value is not null;
    }

    /// <inheritdoc />
    public async ValueTask<bool> DeleteAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        var storageKey = StorageKey(root, key);

        if (await _storage.GetAsync(storageKey, cancellationToken).ConfigureAwait(true) is null)
        {
            return false;
        }

        await _storage.RemoveAsync(storageKey, cancellationToken).ConfigureAwait(true);

        return true;
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<string>> ListAsync(
      AppStorageRoot root,
      string? prefix = null,
      CancellationToken cancellationToken = default)
    {
        var rootPrefix = KeyPrefix + RootName(root) + "/";
        var filter = AppStorageKey.NormalizePrefix(prefix);
        List<string> keys = [];

        foreach (var key in await _storage.KeysAsync(cancellationToken).ConfigureAwait(true))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!key.StartsWith(rootPrefix, StringComparison.Ordinal))
            {
                continue;
            }

            var relative = key[rootPrefix.Length..];

            if (filter is null || relative.StartsWith(filter, StringComparison.Ordinal))
            {
                keys.Add(relative);
            }
        }

        keys.Sort(StringComparer.Ordinal);

        return keys;
    }

    private static string StorageKey(AppStorageRoot root, string key) =>
      KeyPrefix + RootName(root) + "/" + AppStorageKey.Normalize(key);

    private static string RootName(AppStorageRoot root) => root switch
    {
        AppStorageRoot.AppData => "appdata",
        AppStorageRoot.Cache => "cache",
        AppStorageRoot.Temporary => "temporary",
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, "Unknown storage root."),
    };
}
