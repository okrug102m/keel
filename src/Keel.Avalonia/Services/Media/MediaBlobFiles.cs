using System.Security.Cryptography;
using System.Text;


namespace Keel.Services.Media;

/// <summary>
/// Names and folder operations of a media cache. A record is named by a hash, never by the server key, and a
/// folder that cannot be read or written only means the bytes are downloaded again.
/// </summary>
internal static class MediaBlobFiles
{
    public const string FileExtension = ".bin";
    public const string TempExtension = ".tmp";

    // The name is the first 128 bits of SHA-256: collisions are excluded for cache keys and the path stays
    // predictable.
    public const int HashChars = 32;

    // How many key-to-name pairs to remember. The table is an accelerator only: when it overflows it is
    // cleared and the names are hashed again.
    public const int NameCacheLimit = 4096;

    private const string CacheFolderName = "media-cache";

    public static TimeSpan OrphanedTempFileAge { get; } = TimeSpan.FromHours(1);

    public static string PathFor(string folder, string name) => Path.Combine(folder, name + FileExtension);

    public static string Hash(string value)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(value));
        return Convert.ToHexString(hash, 0, HashChars / 2).ToLowerInvariant();
    }

    /// <summary>
    /// Deletes a temporary file left by a crashed write. A fresh <c>*.tmp</c> belongs to a write in flight and
    /// is about to be renamed, so it stays.
    /// </summary>
    public static void DeleteOrphanedTemp(string path)
    {
        try
        {
            var info = new FileInfo(path);

            if (info.Exists && DateTime.UtcNow - info.LastWriteTimeUtc < OrphanedTempFileAge)
            {
                return;
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return;
        }

        TryDelete(path);
    }

    public static bool TryEnsureFolder(string folder)
    {
        try
        {
            Directory.CreateDirectory(folder);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The file is held by a reader: the next cleanup takes it.
        }
    }

    public static string DefaultFolder(string appName)
    {
        ApplicationNameRules.Validate(appName, nameof(appName));

        // LocalApplicationData is the per-user folder a roaming profile does not carry: a media cache is
        // downloaded again, and copying hundreds of megabytes at every logon is not worth it. An empty answer
        // is normal in a fresh container, so the temporary folder takes over instead of writing next to the
        // binary.
        var root = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrEmpty(root))
        {
            root = Path.GetTempPath();
        }

        return Path.Combine(root, appName, CacheFolderName);
    }
}
