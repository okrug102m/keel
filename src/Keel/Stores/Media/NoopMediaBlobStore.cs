
namespace Keel.Stores.Media;

/// <summary>
/// <see cref="Keel.Abstractions.Stores.IMediaBlobStore"/> of a head that has no file system, and of a head that replaced nothing:
/// <see cref="IsSupported"/> is <c>false</c>, a read answers <c>null</c> and nothing is kept.
/// </summary>
/// <remarks>
/// <para>
/// A page has no folder to keep the bytes in, so <c>Keel.Avalonia.Web</c> leaves this store in place instead of
/// the file one. The core registers it as well, so a container always answers an <see cref="Keel.Abstractions.Stores.IMediaBlobStore"/>
/// and a screen can take it as a required dependency on every head, including a head built against an older
/// version of the package.
/// </para>
/// <para>
/// <see cref="TryWriteAsync"/> answers <c>false</c>, not the default <c>true</c>: nothing was kept, and the
/// application learns it from the result rather than from <see cref="IsSupported"/>.
/// </para>
/// </remarks>
public sealed class NoopMediaBlobStore : IMediaBlobStore, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public ValueTask<byte[]?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult<byte[]?>(null);
    }

    /// <inheritdoc />
    public ValueTask SetAsync(string key, byte[] bytes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<bool> TryWriteAsync(string key, byte[] bytes, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        // Nothing is kept here, so the honest answer is “not saved” rather than the default “saved”.
        return ValueTask.FromResult(false);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask ClearAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<long> GetSizeAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(0L);
    }
}
