using System.Runtime.InteropServices.JavaScript;
using System.Text;
using Keel.Abstractions;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="ISecretProtector"/> of the browser: AES-GCM through WebCrypto, with a non-extractable key generated
/// once and kept by the browser in IndexedDB.
/// </summary>
/// <remarks>
/// <para>
/// The key never leaves the page: <c>crypto.subtle</c> generates it with <c>extractable: false</c> and the
/// browser refuses to hand out its bytes, so a copy of <c>localStorage</c> without the IndexedDB of the same
/// profile opens nothing. The IV goes in front of the ciphertext, and the key of the entry is the associated
/// data, so a payload moved to another key does not decrypt.
/// </para>
/// <para>
/// This is protection against a copied storage and a script that reads <c>localStorage</c>, not against a
/// script running in the same origin: the page that owns the key can decrypt what it owns. A value that must
/// survive that belongs on the server.
/// </para>
/// <para>
/// A page without <c>crypto.subtle</c> — an insecure context, an old browser, a private window that refused
/// IndexedDB — answers <c>null</c> for every operation, and the store then keeps nothing.
/// </para>
/// </remarks>
public sealed class WebCryptoSecretProtector : ISecretProtector
{
    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsBrowser();

    /// <inheritdoc />
    public async ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var payload = await WebInterop
              .EncryptSecret(key, Encoding.UTF8.GetString(secret.Span))
              .ConfigureAwait(true);

            return payload is null ? null : Convert.FromBase64String(payload);
        }
        catch (JSException)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        cancellationToken.ThrowIfCancellationRequested();

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var secret = await WebInterop
              .DecryptSecret(key, Convert.ToBase64String(payload.Span))
              .ConfigureAwait(true);

            return secret is null ? null : new ReadOnlyMemory<byte>(Encoding.UTF8.GetBytes(secret));
        }
        catch (JSException)
        {
            return null;
        }
    }
}
