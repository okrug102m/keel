using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="ISecretProtector"/> of a Unix system without a key ring the framework can reach: the bytes are
/// kept as they are, and the only protection is the <c>0600</c> mode of the file the store writes.
/// </summary>
/// <remarks>
/// <para>
/// This is a deliberate choice, not an oversight: Linux has several secret services — the Secret Service of the
/// desktop, <c>libsecret</c>, the kernel keyring — and none of them is present on every system, so a framework
/// cannot promise one of them. What it can promise is that the file belongs to the account and nobody else
/// reads it; a value that has to survive something stronger belongs to a head that registers its own
/// <see cref="ISecureStore"/>, for example over <c>libsecret</c>.
/// </para>
/// <para>
/// A disk image of the machine, a root shell and a backup of the home folder therefore contain the secrets. The
/// documentation says so next to the platform table; an application that keeps a long-lived refresh token on
/// Linux has to weigh that.
/// </para>
/// </remarks>
public sealed class UnencryptedSecretProtector : ISecretProtector
{
    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<byte[]?>(secret.ToArray());
    }

    /// <inheritdoc />
    public ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<ReadOnlyMemory<byte>?>(new ReadOnlyMemory<byte>(payload.ToArray()));
    }
}
