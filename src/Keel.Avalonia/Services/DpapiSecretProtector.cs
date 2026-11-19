using System.Security.Cryptography;
using System.Text;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="ISecretProtector"/> of Windows: DPAPI in the scope of the current user, so the payload is readable
/// only by the account that wrote it and a copy of the file on another machine is useless.
/// </summary>
/// <remarks>
/// <para>
/// The key is part of the entropy of the protection: a payload moved from <c>session</c> to <c>refresh</c> does
/// not decrypt under the other key, which DPAPI alone would allow. It also means the keys of one application
/// build cannot be read by another one with a different entropy prefix.
/// </para>
/// <para>
/// <see cref="IsSupported"/> is <c>false</c> outside Windows, where the API throws
/// <see cref="PlatformNotSupportedException"/>; the store then keeps nothing.
/// </para>
/// </remarks>
public sealed class DpapiSecretProtector : ISecretProtector
{
    private const string EntropyPrefix = "Keel:secret:";

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsWindows();

    /// <inheritdoc />
    public ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            return new ValueTask<byte[]?>((byte[]?)null);
        }

        try
        {
            return new ValueTask<byte[]?>(
              ProtectedData.Protect(secret.ToArray(), EntropyFor(key), DataProtectionScope.CurrentUser));
        }
        catch (CryptographicException)
        {
            return new ValueTask<byte[]?>((byte[]?)null);
        }
    }

    /// <inheritdoc />
    public ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        if (!OperatingSystem.IsWindows())
        {
            return new ValueTask<ReadOnlyMemory<byte>?>((ReadOnlyMemory<byte>?)null);
        }

        try
        {
            var secret = ProtectedData.Unprotect(
              payload.ToArray(),
              EntropyFor(key),
              DataProtectionScope.CurrentUser);

            return new ValueTask<ReadOnlyMemory<byte>?>(new ReadOnlyMemory<byte>(secret));
        }
        catch (CryptographicException)
        {
            // Another account, another machine or a corrupted payload: the value is gone, not broken.
            return new ValueTask<ReadOnlyMemory<byte>?>((ReadOnlyMemory<byte>?)null);
        }
    }

    private static byte[] EntropyFor(string key) => SHA256.HashData(Encoding.UTF8.GetBytes(EntropyPrefix + key));
}
