using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="ISecureStore"/> of a platform with no mechanism to protect a secret, and of a head that replaced
/// nothing: <see cref="IsSupported"/> is <c>false</c>, a read answers <c>null</c> and the other calls keep
/// nothing.
/// </summary>
/// <remarks>
/// The core registers it, so a container always answers an <see cref="ISecureStore"/>; a screen checks
/// <see cref="IsSupported"/> before it asks the user for a token it cannot keep.
/// </remarks>
public sealed class NoopSecureStore : ISecureStore
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default)
    {
        _ = AppStorageKey.Normalize(key);
        cancellationToken.ThrowIfCancellationRequested();

        return new ValueTask<string?>((string?)null);
    }

    /// <inheritdoc />
    public ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        _ = AppStorageKey.Normalize(key);
        ArgumentNullException.ThrowIfNull(value);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _ = AppStorageKey.Normalize(key);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.CompletedTask;
    }
}
