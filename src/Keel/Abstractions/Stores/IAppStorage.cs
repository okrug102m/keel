
namespace Keel.Abstractions.Stores;

/// <summary>
/// Files of the application under its three folders: private data, cache and temporary files.
/// </summary>
/// <remarks>
/// <para>
/// A key is relative and belongs to the application: <c>settings/theme.json</c> and <c>media/42.png</c> are
/// keys, not paths. A key may contain folders, and the implementation maps it to a path or to a storage entry
/// on its own. Two roots never see each other's keys.
/// </para>
/// <para>
/// A missing file reads as <c>null</c>, and checking or deleting it answers <c>false</c>. An entry that exists
/// but cannot be read is not reported as missing: <see cref="ReadTextAsync"/> raises the file-system exception,
/// while <see cref="TryReadTextAsync"/> reports <see cref="StorageReadStatus.Unavailable"/>. A write that the
/// platform refuses (a read-only folder, a full disk, a private browser window) completes without an exception,
/// and <see cref="TryWriteAsync"/> answers <c>false</c> so an application can tell that nothing was saved.
/// Cancellation and a broken key are the only calls that fail on purpose.
/// </para>
/// </remarks>
public interface IAppStorage
{
    /// <summary>
    /// Reads the text stored under the key.
    /// </summary>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key; folders inside it are allowed.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The text, or <c>null</c> only when the entry does not exist.</returns>
    /// <exception cref="IOException">The entry exists but the platform could not read it.</exception>
    /// <exception cref="UnauthorizedAccessException">The platform refused access to the entry.</exception>
    ValueTask<string?> ReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads the text and tells a missing entry from an entry the platform could not read.
    /// </summary>
    /// <remarks>
    /// The default implementation calls <see cref="ReadTextAsync"/>: a <c>null</c> becomes
    /// <see cref="StorageReadStatus.Missing"/> and an exception becomes
    /// <see cref="StorageReadStatus.Unavailable"/>. An implementation that can tell the states apart overrides
    /// this method. Cancellation and a broken key still raise.
    /// </remarks>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key; folders inside it are allowed.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The text, a missing entry or an unavailable entry.</returns>
    async ValueTask<StorageReadResult> TryReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        try
        {
            var text = await ReadTextAsync(root, key, cancellationToken).ConfigureAwait(false);

            return text is null ? StorageReadResult.Missing : StorageReadResult.Found(text);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (exception is IOException
                                            or UnauthorizedAccessException
                                            or NotSupportedException
                                            or System.Security.SecurityException)
        {
            return StorageReadResult.Unavailable;
        }
    }

    /// <summary>
    /// Writes the text under the key, replacing what was there. A file implementation writes a temporary file
    /// and renames it, so a reader never sees half of the text.
    /// </summary>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key; folders inside it are allowed.</param>
    /// <param name="text">Text to store.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    ValueTask WriteTextAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the text under the key and reports whether it was saved, so a caller can tell the user that a
    /// setting did not survive instead of guessing after a restart.
    /// </summary>
    /// <remarks>
    /// A read-only folder, a full disk and a private browser window answer <c>false</c> instead of raising, just as
    /// <see cref="WriteTextAsync"/> stays silent: the difference is only the answer. The default implementation
    /// calls <see cref="WriteTextAsync"/> and answers <c>true</c>, so a head written before this member existed
    /// keeps compiling and keeps its old behavior.
    /// </remarks>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key; folders inside it are allowed.</param>
    /// <param name="text">Text to store.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the text was saved; <c>false</c> when the platform refused the write.</returns>
    async ValueTask<bool> TryWriteAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default)
    {
        await WriteTextAsync(root, key, text, cancellationToken).ConfigureAwait(false);

        return true;
    }

    /// <summary>
    /// Tells whether the key exists.
    /// </summary>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the entry exists; <c>false</c> when it is absent or cannot be read.</returns>
    ValueTask<bool> ExistsAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the key; an unknown key is not an error.
    /// </summary>
    /// <param name="root">Folder the key belongs to.</param>
    /// <param name="key">Relative key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when an entry was removed, <c>false</c> when there was nothing to remove.</returns>
    ValueTask<bool> DeleteAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Lists the keys of the root, so an application can clear a cache or show what it has kept.
    /// </summary>
    /// <param name="root">Folder to list.</param>
    /// <param name="prefix">Only keys that start with this text; <c>null</c> lists everything.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>Keys relative to the root, with <c>/</c> between folders, sorted ordinally.</returns>
    ValueTask<IReadOnlyList<string>> ListAsync(
      AppStorageRoot root,
      string? prefix = null,
      CancellationToken cancellationToken = default);
}
