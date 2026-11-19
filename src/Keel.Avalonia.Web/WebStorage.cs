using Keel.Abstractions;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="IWebStorage"/> over localStorage of the page: the first call imports the module of the bridge and
/// every later call reuses it.
/// </summary>
public sealed class WebStorage : IWebStorage, IKeelDefault
{
    /// <inheritdoc />
    public async ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        return WebInterop.GetItem(key);
    }

    /// <inheritdoc />
    public async ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        _ = await TrySetAsync(key, value, cancellationToken).ConfigureAwait(true);
    }

    /// <inheritdoc />
    public async ValueTask<bool> TrySetAsync(
      string key,
      string value,
      CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(value);

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        return WebInterop.SetItem(key, value);
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        WebInterop.RemoveItem(key);
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<string>> KeysAsync(CancellationToken cancellationToken = default)
    {
        await WebInterop.Ready.ConfigureAwait(true);
        cancellationToken.ThrowIfCancellationRequested();

        return WebInterop.Keys();
    }
}
