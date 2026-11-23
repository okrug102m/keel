using System.Text;
using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IAppStorage"/> over the folders of the application: a private folder that survives every run, a
/// cache folder the platform may clear and a temporary folder that may disappear at any moment.
/// </summary>
/// <remarks>
/// <para>
/// A write goes to a temporary file next to the target and is renamed over it, so a reader never sees half of
/// the text and an interrupted write leaves the previous value in place. On a Unix system the file is created
/// with the <c>0600</c> mode: settings of an application are not for other accounts.
/// </para>
/// <para>
/// Nothing here throws because of the file system: a missing file reads as <c>null</c>, a folder without write
/// access only means the value was not saved and <see cref="TryWriteAsync"/> answers <c>false</c>. Only a broken
/// key — a rooted one or one with <c>..</c> — and a cancelled call raise.
/// </para>
/// </remarks>
public sealed class FileAppStorage : IAppStorage, IKeelDefault
{
    private const string TemporaryMarker = ".keel-tmp-";

    private readonly string _appData;
    private readonly string _cache;
    private readonly string _temporary;
    private readonly string[] _roots;

    /// <summary>
    /// Creates the storage over the three folders.
    /// </summary>
    /// <param name="appDataFolder">Private folder that survives every run.</param>
    /// <param name="cacheFolder">Folder the platform may clear when it needs space.</param>
    /// <param name="temporaryFolder">Folder for files that may disappear at any moment.</param>
    public FileAppStorage(string appDataFolder, string cacheFolder, string temporaryFolder)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(appDataFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(cacheFolder);
        ArgumentException.ThrowIfNullOrWhiteSpace(temporaryFolder);

        _appData = Path.GetFullPath(appDataFolder);
        _cache = Path.GetFullPath(cacheFolder);
        _temporary = Path.GetFullPath(temporaryFolder);
        _roots = [_appData, _cache, _temporary];
    }

    /// <summary>
    /// Creates the storage over one folder of the application; the cache and the temporary folder are its
    /// subfolders, which is what a sandboxed platform such as Android or iOS gives.
    /// </summary>
    /// <param name="appDataFolder">Private folder that survives every run.</param>
    public FileAppStorage(string appDataFolder)
      : this(
        appDataFolder,
        Path.Combine(appDataFolder, "Cache"),
        Path.Combine(appDataFolder, "Temporary"))
    {
    }

    /// <summary>
    /// Creates the storage over the folders of the current platform under <see cref="KeelRuntime.ApplicationName"/>.
    /// </summary>
    /// <returns>Storage over the folders of the current platform.</returns>
    public static FileAppStorage CreateDefault() => CreateDefault(KeelRuntime.ApplicationName);

    /// <summary>
    /// Creates the storage over the folders of the current platform: application data under the per-user
    /// settings folder, cache under the per-user local folder, temporary files under the temporary folder.
    /// </summary>
    /// <param name="appName">Application name used as the folder under each platform folder.</param>
    /// <remarks>
    /// An empty answer of the platform — a fresh container, a mode without a home folder — falls back to the
    /// temporary folder instead of writing next to the binary.
    /// </remarks>
    /// <returns>Storage over the folders of the application.</returns>
    /// <exception cref="ArgumentException">The name cannot be used as a folder name.</exception>
    public static FileAppStorage CreateDefault(string appName)
    {
        ApplicationNameRules.Validate(appName, nameof(appName));

        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (string.IsNullOrEmpty(appData))
        {
            appData = Path.GetTempPath();
        }

        appData = Path.Combine(appData, appName);

        var cache = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        cache = string.IsNullOrEmpty(cache)
          ? Path.Combine(appData, "Cache")
          : Path.Combine(cache, appName, "Cache");

        return new FileAppStorage(appData, cache, Path.Combine(Path.GetTempPath(), appName, "Temporary"));
    }

    /// <summary>Private folder that survives every run.</summary>
    internal string AppDataFolder => _appData;

    /// <summary>Folder the platform may clear when it needs space.</summary>
    internal string CacheFolder => _cache;

    /// <summary>Folder for files that may disappear at any moment.</summary>
    internal string TemporaryFolder => _temporary;

    /// <inheritdoc />
    public async ValueTask<string?> ReadTextAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        var path = PathFor(root, key);

        try
        {
            return await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async ValueTask WriteTextAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default)
    {
        _ = await TryWriteAsync(root, key, text, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask<bool> TryWriteAsync(
      AppStorageRoot root,
      string key,
      string text,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(text);

        var path = PathFor(root, key);
        var folder = Path.GetDirectoryName(path)!;
        var temporary = path + TemporaryMarker + Guid.NewGuid().ToString("N");

        try
        {
            Directory.CreateDirectory(folder);

            await using (var stream = new FileStream(
              temporary,
              new FileStreamOptions
              {
                  Mode = FileMode.CreateNew,
                  Access = FileAccess.Write,
                  Share = FileShare.None,
                  Options = FileOptions.Asynchronous,
              }))
            {
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }

                await stream.WriteAsync(Encoding.UTF8.GetBytes(text), cancellationToken).ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            // The finished file replaces the previous one in one step: a reader sees either the old text or
            // the new one, never the middle of a write.
            File.Move(temporary, path, overwrite: true);

            return true;
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
            // A read-only folder, a full disk or a blocked path: the value was not saved, and the caller can
            // tell the user instead of discovering it after a restart.
            DeleteQuietly(temporary);

            return false;
        }
    }

    /// <inheritdoc />
    public ValueTask<bool> ExistsAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return new ValueTask<bool>(File.Exists(PathFor(root, key)));
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
            return new ValueTask<bool>(false);
        }
    }

    /// <inheritdoc />
    public ValueTask<bool> DeleteAsync(
      AppStorageRoot root,
      string key,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var path = PathFor(root, key);

            if (!File.Exists(path))
            {
                return new ValueTask<bool>(false);
            }

            File.Delete(path);

            return new ValueTask<bool>(true);
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
            return new ValueTask<bool>(false);
        }
    }

    /// <inheritdoc />
    public async ValueTask<IReadOnlyList<string>> ListAsync(
      AppStorageRoot root,
      string? prefix = null,
      CancellationToken cancellationToken = default)
    {
        var rootPath = PathFor(root);
        var filter = AppStorageKey.NormalizePrefix(prefix);
        // A sandbox gives one folder for everything, so the cache and the temporary folder sit inside the data
        // folder; their keys still belong to their own root and must not appear in its listing.
        var nested = _roots.Where(other => other != rootPath).ToArray();

        return await Task.Run(() => ListCore(rootPath, nested, filter, cancellationToken), cancellationToken)
          .ConfigureAwait(false);
    }

    private static List<string> ListCore(
      string rootPath,
      string[] nested,
      string? prefix,
      CancellationToken cancellationToken)
    {
        List<string> keys = [];

        if (!Directory.Exists(rootPath))
        {
            return keys;
        }

        try
        {
            foreach (var path in Directory.EnumerateFiles(rootPath, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();

                var name = Path.GetFileName(path);
                if (name.Contains(TemporaryMarker, StringComparison.Ordinal) || nested.Any(root => IsInside(root, path)))
                {
                    continue;
                }

                var key = Path.GetRelativePath(rootPath, path).Replace(Path.DirectorySeparatorChar, '/');

                if (prefix is null || key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    keys.Add(key);
                }
            }
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
            // A folder removed while it was being listed: the keys collected so far are still an answer.
        }

        keys.Sort(StringComparer.Ordinal);

        return keys;
    }

    private string PathFor(AppStorageRoot root) => root switch
    {
        AppStorageRoot.AppData => _appData,
        AppStorageRoot.Cache => _cache,
        AppStorageRoot.Temporary => _temporary,
        _ => throw new ArgumentOutOfRangeException(nameof(root), root, "Unknown storage root."),
    };

    private string PathFor(AppStorageRoot root, string key) =>
      Path.Combine(PathFor(root), AppStorageKey.Normalize(key).Replace('/', Path.DirectorySeparatorChar));

    private static bool IsInside(string folder, string path)
    {
        var relative = Path.GetRelativePath(folder, path);

        return !Path.IsPathRooted(relative)
          && relative != ".."
          && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }

    private static void DeleteQuietly(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (IsFileSystemFailure(exception))
        {
        }
    }

    private static bool IsFileSystemFailure(Exception exception) =>
      exception is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException;
}
