namespace Keel.Abstractions.Stores;

/// <summary>
/// Result of <see cref="IAppStorage.TryReadTextAsync"/>: the text, a missing entry or an entry the platform
/// could not read.
/// </summary>
public readonly struct StorageReadResult
{
    private StorageReadResult(StorageReadStatus status, string? text)
    {
        Status = status;
        Text = text;
    }

    /// <summary>What happened to the entry.</summary>
    public StorageReadStatus Status { get; }

    /// <summary>The text when <see cref="Status"/> is <see cref="StorageReadStatus.Found"/>; otherwise <c>null</c>.</summary>
    public string? Text { get; }

    /// <summary>Whether the entry was read.</summary>
    public bool IsFound => Status == StorageReadStatus.Found;

    /// <summary>Whether the entry does not exist.</summary>
    public bool IsMissing => Status == StorageReadStatus.Missing;

    /// <summary>Whether the entry exists but could not be read.</summary>
    public bool IsUnavailable => Status == StorageReadStatus.Unavailable;

    /// <summary>Creates a result for a read entry.</summary>
    /// <param name="text">Text read from the entry.</param>
    /// <returns>A result whose status is <see cref="StorageReadStatus.Found"/>.</returns>
    public static StorageReadResult Found(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        return new StorageReadResult(StorageReadStatus.Found, text);
    }

    /// <summary>A result for an entry that does not exist.</summary>
    public static StorageReadResult Missing { get; } = new(StorageReadStatus.Missing, null);

    /// <summary>A result for an entry the platform could not read.</summary>
    public static StorageReadResult Unavailable { get; } = new(StorageReadStatus.Unavailable, null);
}
