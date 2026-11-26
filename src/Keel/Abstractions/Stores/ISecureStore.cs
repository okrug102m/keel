namespace Keel.Abstractions.Stores;

/// <summary>
/// Secrets of the application — a session token, a refresh key, a password — kept by the platform in the place
/// it protects: DPAPI on Windows, Keystore on Android, Keychain on Apple systems and WebCrypto in a page.
/// </summary>
/// <remarks>
/// <para>
/// The contract has no platform type in it: a key is a name the application chose, a value is a string, and the
/// answer to “which mechanism keeps it” is <see cref="IsSupported"/> rather than a cast. A platform that cannot
/// protect anything answers <c>false</c>, and every call then completes without an error: reading gives
/// <c>null</c>, writing only loses the value and <see cref="TrySetAsync"/> answers <c>false</c>. An application
/// therefore keeps working on a head without a secure store instead of asking which platform it was built for,
/// and a “remember me” screen can tell the user that the token was not kept.
/// </para>
/// <para>
/// A missing entry, an entry written by another machine account, a corrupted payload and a refusal of the
/// platform all read as <c>null</c>: a secret that cannot be recovered is a secret the application does not have
/// and has to ask the user for again. An entry that exists but cannot be read is also <c>null</c> and is reported
/// once to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>. Only a cancelled call and an invalid key — empty,
/// rooted or containing <c>..</c> — raise.
/// </para>
/// <para>
/// This is not a replacement for the system settings of a platform and not a general-purpose key-value store:
/// it keeps a handful of short values, not documents — those belong to <see cref="Keel.Abstractions.Stores.ISettingsStore"/>.
/// </para>
/// </remarks>
public interface ISecureStore
{
    /// <summary>
    /// Whether the platform can protect a value here. <c>false</c> is the honest answer of a head without a
    /// mechanism, of a page in a private window and of a system that refused the Keystore: the calls still run,
    /// they just keep nothing.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// Reads the secret stored under the key.
    /// </summary>
    /// <param name="key">Key the application chose; folders inside it are allowed.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The secret, or <c>null</c> when there is none or it cannot be recovered.</returns>
    ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the secret under the key, replacing what was there.
    /// </summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="value">Secret to keep.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stores the secret under the key and reports whether it was kept, so a “remember me” screen does not promise
    /// a session the next launch will not have.
    /// </summary>
    /// <remarks>
    /// A head without a mechanism, a protector that answered <c>null</c> and a platform that refused the write all
    /// answer <c>false</c> instead of raising. The default implementation calls <see cref="SetAsync"/> and answers
    /// <c>true</c>, so a store written before this member existed keeps compiling and keeps its old behavior.
    /// </remarks>
    /// <param name="key">Key the application chose.</param>
    /// <param name="value">Secret to keep.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns><c>true</c> when the secret was kept; <c>false</c> when it was not.</returns>
    async ValueTask<bool> TrySetAsync(string key, string value, CancellationToken cancellationToken = default)
    {
        await SetAsync(key, value, cancellationToken).ConfigureAwait(false);

        return true;
    }

    /// <summary>
    /// Removes the secret stored under the key; an unknown key is not an error.
    /// </summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default);
}
