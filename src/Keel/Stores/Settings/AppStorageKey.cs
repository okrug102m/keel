namespace Keel.Stores.Settings;

/// <summary>
/// Rules of a storage key shared by the file and the web implementations, so a key means the same thing
/// everywhere: a relative path with <c>/</c> between folders.
/// </summary>
internal static class AppStorageKey
{
    /// <summary>
    /// Returns the key with <c>/</c> separators, rejecting what would leave the root of the storage.
    /// </summary>
    /// <param name="key">Key written by the application.</param>
    /// <returns>Normalized key.</returns>
    /// <exception cref="ArgumentException">The key is empty, rooted, or contains an empty, <c>.</c> or <c>..</c> segment.</exception>
    internal static string Normalize(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (key[0] is '/' or '\\' || (key.Length > 1 && key[1] == ':'))
        {
            throw new ArgumentException("A storage key is relative: it must not start with a root.", nameof(key));
        }

        var segments = key.Split(['/', '\\']);

        foreach (var segment in segments)
        {
            if (segment.Length == 0 || segment == "." || segment == "..")
            {
                throw new ArgumentException(
                  "A storage key must not contain an empty, '.' or '..' segment.",
                  nameof(key));
            }
        }

        return string.Join('/', segments);
    }

    /// <summary>
    /// Normalizes a listing prefix; an empty prefix means "everything".
    /// </summary>
    /// <param name="prefix">Prefix written by the application.</param>
    /// <returns>The prefix without a trailing separator, or <c>null</c> when everything is listed.</returns>
    internal static string? NormalizePrefix(string? prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            return null;
        }

        return Normalize(prefix.TrimEnd('/', '\\'));
    }
}
