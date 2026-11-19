namespace Keel.Abstractions;

/// <summary>
/// Keeps the bytes of downloaded media between runs, so a preview or an animation opens without a request
/// after a restart, a container change or an eviction from the in-memory cache.
/// </summary>
/// <remarks>
/// <para>
/// The key is a string the application owns, and a variant is a part of it, usually after a separator:
/// <c>"fileId|preview"</c>. A preview and the original of the same file therefore never replace each other.
/// </para>
/// <para>
/// The store is an acceleration, not a source of truth. A read that cannot reach the media answers
/// <c>null</c>, and a write that cannot reach it stays silent: the application downloads the bytes again and
/// the screen keeps working.
/// </para>
/// <para>
/// A page has no file system, so <c>Keel.Avalonia.Web</c> does not register an implementation. Ask the
/// container for the service and fall back to the network when it is absent.
/// </para>
/// </remarks>
public interface IMediaBlobStore
{
    /// <summary>
    /// Returns the bytes stored under the key, or <c>null</c> when nothing is stored or the record cannot be
    /// read. A missing record is a normal answer, not an error. Callers that ask for one key at the same moment
    /// may receive the same array, so the bytes are read-only for the application.
    /// </summary>
    /// <param name="key">Key the application chose; empty keys are ignored.</param>
    /// <param name="cancellationToken">Cancels the wait for the bytes.</param>
    ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the bytes under the key, replacing the previous record. An empty key or empty bytes are ignored:
    /// an empty record is indistinguishable from a missing one.
    /// </summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="bytes">Bytes to keep; the store takes them for the duration of the call.</param>
    /// <param name="cancellationToken">Cancels the wait for the write, not the write itself.</param>
    ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default);

    /// <summary>Removes the record; an unknown key is ignored.</summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="cancellationToken">Cancels the call before it reaches the disk.</param>
    ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Removes every record of the store.</summary>
    /// <param name="cancellationToken">Cancels the call between two files.</param>
    ValueTask ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Returns the number of bytes the store occupies. The answer comes from the index rather than from reading
    /// every record, so it is cheap enough to call before a download.
    /// </summary>
    /// <param name="cancellationToken">Cancels the wait for the index.</param>
    ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default);
}
