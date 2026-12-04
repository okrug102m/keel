using System.Runtime.InteropServices.JavaScript;
using System.Text;

namespace Keel.Services.Secrets;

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
/// <para>
/// <c>crypto.subtle</c> exists only in a secure context: a page served over <c>http://</c> from a host other than
/// <c>localhost</c> has none, and there is no point in reporting a store that would lose every value. So
/// <see cref="IsSupported"/> asks the page instead of answering from the platform alone: until the module of the
/// bridge is imported the answer is the conservative <c>false</c>, and the first answer that arrives is kept.
/// </para>
/// </remarks>
public sealed class WebCryptoSecretProtector : ISecretProtector
{
    private readonly Func<bool> _isBrowser;
    private readonly IWebCryptoPage _page;
    private volatile bool _answered;
    private volatile bool _supported;

    /// <summary>Creates the protector over the bridge of the page.</summary>
    public WebCryptoSecretProtector()
      : this(OperatingSystem.IsBrowser, InteropWebCryptoPage.Instance)
    {
    }

    /// <summary>Creates the protector over the parts a test replaces.</summary>
    /// <param name="isBrowser">Whether the process is a page.</param>
    /// <param name="page">Page the answers about WebCrypto come from.</param>
    internal WebCryptoSecretProtector(Func<bool> isBrowser, IWebCryptoPage page)
    {
        ArgumentNullException.ThrowIfNull(isBrowser);
        ArgumentNullException.ThrowIfNull(page);

        _isBrowser = isBrowser;
        _page = page;
    }

    /// <inheritdoc />
    public bool IsSupported
    {
        get
        {
            if (_answered)
            {
                return _supported;
            }

            // Before the module is imported there is nothing to ask, and a head that is not a page has no
            // WebCrypto at all: the conservative answer keeps an application from promising a store it lacks.
            if (!_isBrowser() || !_page.Ready.IsCompletedSuccessfully)
            {
                return false;
            }

            try
            {
                _supported = _page.HasSubtleCrypto();
            }
            catch
            {
                // The bridge finished but the call failed: the answer is not cached, the next call asks again.
                return false;
            }

            _answered = true;

            return _supported;
        }
    }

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
              .EncryptSecret(key, "v2:" + Convert.ToBase64String(secret.Span))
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

            if (secret is null)
            {
                return null;
            }

            if (secret.StartsWith("v2:", StringComparison.Ordinal))
            {
                try
                {
                    return new ReadOnlyMemory<byte>(Convert.FromBase64String(secret.Substring(3)));
                }
                catch (FormatException)
                {
                    return null;
                }
            }

            // Records written before the version prefix carry the UTF-8 text the old bridge passed in.
            return new ReadOnlyMemory<byte>(Encoding.UTF8.GetBytes(secret));
        }
        catch (JSException)
        {
            return null;
        }
    }
}

/// <summary>
/// The part of the page the protector asks before it promises a store: whether the module of the bridge is
/// imported and whether the page exposes <c>crypto.subtle</c>.
/// </summary>
internal interface IWebCryptoPage
{
    /// <summary>Completes when the module of the bridge is imported.</summary>
    Task Ready { get; }

    /// <summary>Whether the page exposes <c>crypto.subtle</c>; asked only after <see cref="Ready"/>.</summary>
    /// <returns><c>true</c> when the page can encrypt with WebCrypto.</returns>
    bool HasSubtleCrypto();
}

/// <summary>The bridge of the real page.</summary>
internal sealed class InteropWebCryptoPage : IWebCryptoPage
{
    /// <summary>The one page of the process.</summary>
    internal static InteropWebCryptoPage Instance { get; } = new();

    /// <inheritdoc />
    public Task Ready => WebInterop.Ready;

    /// <inheritdoc />
    public bool HasSubtleCrypto() => WebInterop.HasSubtleCrypto();
}
