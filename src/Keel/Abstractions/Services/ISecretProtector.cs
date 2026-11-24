namespace Keel.Abstractions.Services;

/// <summary>
/// The part of a secure store only the platform owns: turning the bytes of a secret into the bytes that are
/// written to the storage and back. DPAPI, the Android Keystore, WebCrypto and an unencrypted file are all the
/// same shape from here, so the store, the key rules and the “nothing throws” behavior are written once.
/// </summary>
/// <remarks>
/// <para>
/// The protector is the port a platform package registers, not an API an application calls: a screen uses
/// <see cref="Keel.Abstractions.Stores.ISecureStore"/>. A system that keeps the secret itself — the Keychain of macOS and iOS — does not
/// fit an encrypt/decrypt pair, so those heads implement <see cref="Keel.Abstractions.Stores.ISecureStore"/> directly.
/// </para>
/// <para>
/// The key travels with the bytes because a protector binds the payload to it: a value moved from one key to
/// another must not be readable, and a platform that supports associated data puts the key there. A protector
/// that cannot do its work answers <c>null</c> instead of raising: a refusal of the platform is an answer, and
/// the store turns it into “no value”.
/// </para>
/// </remarks>
public interface ISecretProtector
{
    /// <summary>
    /// Whether the mechanism is available on this machine and in this process.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Protects the secret for the key.
    /// </summary>
    /// <param name="key">Key the secret belongs to; the same one is passed to <see cref="UnprotectAsync"/>.</param>
    /// <param name="secret">Bytes of the secret, usually UTF-8 of the string the application gave.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The bytes to store, or <c>null</c> when the platform refused to protect them.</returns>
    ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Recovers a secret protected for the key.
    /// </summary>
    /// <param name="key">Key the secret was protected for.</param>
    /// <param name="payload">Bytes the store holds.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The bytes of the secret, or <c>null</c> when they cannot be recovered.</returns>
    ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default);
}
