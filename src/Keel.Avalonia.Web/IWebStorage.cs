namespace Keel.Abstractions;

/// <summary>
/// Key-value storage of the browser: localStorage of the page, which survives a reload of the tab and dies with
/// the browser profile. It is not a file system and not a window store: a value is a string the application
/// owns.
/// </summary>
/// <remarks>
/// A page in a private window may refuse to store anything; the calls then complete without an error and the
/// answer of <see cref="GetAsync"/> is <c>null</c>, so an application that only keeps a setting keeps working.
/// </remarks>
public interface IWebStorage
{
    /// <summary>Returns the value stored under the key, or <c>null</c> when there is none.</summary>
    /// <param name="key">Key the application chose; the bridge adds its own prefix.</param>
    /// <param name="cancellationToken">Cancels the call before it reaches the page.</param>
    ValueTask<string?> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>Stores the value under the key, replacing the previous one.</summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="value">Value to keep.</param>
    /// <param name="cancellationToken">Cancels the call before it reaches the page.</param>
    ValueTask SetAsync(string key, string value, CancellationToken cancellationToken = default);

    /// <summary>Removes the value stored under the key; an unknown key is ignored.</summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="cancellationToken">Cancels the call before it reaches the page.</param>
    ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default);
}
