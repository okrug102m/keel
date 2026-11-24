using System.Security.Cryptography;
using System.Text;


namespace Keel.Stores.Secrets;

/// <summary>
/// What every <see cref="Keel.Abstractions.Stores.ISecureStore"/> of a head shares: the key rules, the answer of an unsupported platform
/// and the promise that a refusal of the system is not an exception.
/// </summary>
/// <remarks>
/// <para>
/// A head implements three byte-level operations — read, write and delete — and the base turns them into the
/// string contract. The key is normalized before it reaches them, so a rooted key or one with <c>..</c> raises
/// the same <see cref="ArgumentException"/> on every platform instead of escaping a folder somewhere.
/// </para>
/// <para>
/// A failure of the platform is silent: the read answers <c>null</c>, the write keeps nothing and
/// <see cref="TrySetAsync"/> answers <c>false</c>. Only a cancelled call is passed to the caller.
/// </para>
/// </remarks>
public abstract class SecureStoreBase : ISecureStore
{
    /// <inheritdoc />
    public abstract bool IsSupported { get; }

    /// <inheritdoc />
    public async ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        var normalized = AppStorageKey.Normalize(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return null;
        }

        byte[]? secret;

        try
        {
            secret = await ReadSecretAsync(normalized, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsPlatformFailure(exception))
        {
            return null;
        }

        return secret is null ? null : Encoding.UTF8.GetString(secret);
    }

    /// <inheritdoc />
    public async ValueTask SetAsync(
      string key,
      string value,
      CancellationToken cancellationToken = default)
    {
        _ = await TrySetAsync(key, value, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<bool> TrySetAsync(
      string key,
      string value,
      CancellationToken cancellationToken = default)
    {
        var normalized = AppStorageKey.Normalize(key);
        ArgumentNullException.ThrowIfNull(value);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return false;
        }

        try
        {
            return await TryWriteSecretAsync(normalized, Encoding.UTF8.GetBytes(value), cancellationToken)
              .ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsPlatformFailure(exception))
        {
            // A locked system, a refused Keystore, a missing page API: the value was not saved, and the caller
            // learns it from the answer instead of from a restart that lost the session.
            return false;
        }
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        var normalized = AppStorageKey.Normalize(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!IsSupported)
        {
            return;
        }

        try
        {
            await DeleteSecretAsync(normalized, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (IsPlatformFailure(exception))
        {
            // An entry that cannot be removed is an entry the next read reports as absent anyway.
        }
    }

    /// <summary>
    /// Reads the bytes of the secret.
    /// </summary>
    /// <param name="key">Normalized key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The bytes, or <c>null</c> when there is no secret or it cannot be recovered.</returns>
    protected abstract ValueTask<byte[]?> ReadSecretAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Writes the bytes of the secret, replacing the previous value, and reports whether they were kept.
    /// </summary>
    /// <remarks>
    /// The default implementation calls <see cref="WriteSecretAsync"/> and answers <c>true</c>, so a head written
    /// before this member existed keeps its old behavior. A head that can tell — a protector that answered
    /// <c>null</c>, a storage that refused the write, a Keychain that declined — overrides it and answers the
    /// truth.
    /// </remarks>
    /// <param name="key">Normalized key.</param>
    /// <param name="secret">Bytes to keep.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the secret was kept; <c>false</c> when it was not.</returns>
    protected virtual async ValueTask<bool> TryWriteSecretAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken)
    {
        await WriteSecretAsync(key, secret, cancellationToken).ConfigureAwait(false);

        return true;
    }

    /// <summary>
    /// Writes the bytes of the secret, replacing the previous value.
    /// </summary>
    /// <param name="key">Normalized key.</param>
    /// <param name="secret">Bytes to keep.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    protected abstract ValueTask WriteSecretAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken);

    /// <summary>
    /// Deletes the secret; an unknown key is not an error.
    /// </summary>
    /// <param name="key">Normalized key.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    protected abstract ValueTask DeleteSecretAsync(string key, CancellationToken cancellationToken);

    /// <summary>
    /// Tells whether an exception is the platform refusing the operation rather than a defect of the code.
    /// </summary>
    /// <param name="exception">Exception raised by the platform.</param>
    /// <returns><c>true</c> when the caller should see an absent value instead of the exception.</returns>
    protected virtual bool IsPlatformFailure(Exception exception) =>
      exception is CryptographicException
        or IOException
        or UnauthorizedAccessException
        or NotSupportedException
        or DllNotFoundException
        or EntryPointNotFoundException
        or FormatException
        or System.Security.SecurityException;
}
