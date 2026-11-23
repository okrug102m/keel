using Keel.Models;

namespace Keel.Abstractions;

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
/// Nothing here throws because of a missing file: reading answers <c>null</c>, checking and deleting answer
/// <c>false</c>. A write that the platform refuses (a read-only folder, a full disk, a private browser window)
/// completes without an exception as well, and <see cref="TryWriteAsync"/> answers <c>false</c> so an application
/// can tell that nothing was saved. Cancellation is the only call that fails on purpose.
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
    /// <returns>The text, or <c>null</c> when the entry does not exist or cannot be read.</returns>
    ValueTask<string?> ReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default);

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
