namespace Keel.Abstractions.Stores;

/// <summary>Outcome of an attempt to read an entry of <see cref="IAppStorage"/>.</summary>
public enum StorageReadStatus
{
    /// <summary>The entry does not exist.</summary>
    Missing = 0,

    /// <summary>The entry was read; <see cref="StorageReadResult.Text"/> holds the text.</summary>
    Found = 1,

    /// <summary>The entry exists but the platform refused or failed to read it.</summary>
    Unavailable = 2,
}
