

namespace Keel.Models.Storage;

/// <summary>
/// Folder an <see cref="Keel.Abstractions.Stores.IAppStorage"/> keeps a file in. The platform decides where the folder is; the
/// application only chooses which of the three lifetimes a file needs.
/// </summary>
public enum AppStorageRoot
{
    /// <summary>
    /// Private files that survive every run and are kept by the backup of the platform: settings, a downloaded
    /// folder of the user, an offline copy that must not disappear.
    /// </summary>
    AppData,

    /// <summary>
    /// Files the platform may delete when it needs space: an image cache, a copy of a remote document. Missing
    /// them is normal, and the application builds them again.
    /// </summary>
    Cache,

    /// <summary>
    /// Files that may be deleted at any moment, even while the application runs: an export in progress, a
    /// picture waiting to be attached.
    /// </summary>
    Temporary,
}
