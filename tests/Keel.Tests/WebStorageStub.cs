using Keel.Abstractions;

namespace Keel.Tests;

/// <summary>
/// localStorage of a page replaced by a dictionary. The web storage of Keel has no browser API in it, so the
/// only part a test has to stand in for is the port itself.
/// </summary>
internal sealed class WebStorageStub : IWebStorage
{
    private readonly Dictionary<string, string> _items = new(StringComparer.Ordinal);

    /// <summary>A store that forgets every write, like the storage of a private window.</summary>
    public bool RefusesWrites { get; init; }

    /// <summary>What the store holds, by the key the application asked for.</summary>
    public IReadOnlyDictionary<string, string> Items => _items;

    /// <inheritdoc />
    public ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<string?>(_items.TryGetValue(key, out var value) ? value : null);
    }

    /// <inheritdoc />
    public async ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        _ = await TrySetAsync(key, value, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public ValueTask<bool> TrySetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (RefusesWrites)
        {
            return new ValueTask<bool>(false);
        }

        _items[key] = value;

        return new ValueTask<bool>(true);
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _ = _items.Remove(key);

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask<IReadOnlyList<string>> KeysAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<IReadOnlyList<string>>(_items.Keys.ToArray());
    }
}
