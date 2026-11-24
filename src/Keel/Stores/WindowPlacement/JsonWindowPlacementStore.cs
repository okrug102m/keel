using System.Text.Json;

namespace Keel.Stores.WindowPlacement;

/// <summary>
/// Keeps window sizes and positions in a JSON file under the per-user application data folder, falling back to
/// the temporary folder when the first one is empty or not writable — which is a normal case on Linux and
/// macOS, not an error.
/// </summary>
/// <remarks>
/// <para>
/// Nothing here throws: an unreadable or read-only file only means the window opens where it would have opened
/// without the store.
/// </para>
/// <para>
/// The store stays on its own file instead of using <see cref="Keel.Abstractions.Stores.IAppStorage"/>: it lives in the core assembly,
/// and the platform package that owns <c>FileAppStorage</c> depends on the core, not the other way round. The
/// other reason is the shape of <see cref="Keel.Abstractions.Stores.IWindowPlacementStore"/>: it is synchronous, because a window is
/// placed while it is created, and the one small file is not worth an asynchronous load with a first window
/// that loses its position. The web head, where a page has no files, replaces it with its own store over
/// localStorage.
/// </para>
/// </remarks>
public sealed class JsonWindowPlacementStore : IWindowPlacementStore, IKeelDefault
{
    private const string FileName = "window-placements.json";
    private const string TemporarySuffix = ".tmp";

    private readonly object _gate = new();
    private readonly string _path;
    private Dictionary<string, WindowPlacementState>? _states;

    /// <summary>
    /// Creates the store over the default file location of <see cref="Keel.Runtime.KeelRuntime.ApplicationName"/>.
    /// </summary>
    public JsonWindowPlacementStore()
        : this(DefaultPath(KeelRuntime.ApplicationName))
    {
    }

    /// <summary>
    /// Creates the store over the default file of <paramref name="appName"/>: a JSON file under the
    /// per-user application data folder.
    /// </summary>
    /// <param name="appName">Application name used as the folder under the application data folder.</param>
    /// <returns>The store over the default file of the application.</returns>
    /// <exception cref="ArgumentException">The name cannot be used as a folder name.</exception>
    public static JsonWindowPlacementStore CreateDefault(string appName) => new(DefaultPath(appName));

    /// <summary>
    /// Creates the store over an explicit file, which is what a test uses to keep its own copy.
    /// </summary>
    /// <param name="path">Full path of the JSON file; its folder is created on the first save.</param>
    public JsonWindowPlacementStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _path = path;
    }

    /// <summary>File the states are kept in.</summary>
    internal string FilePath => _path;

    /// <inheritdoc />
    public WindowPlacementState? TryGet(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return null;
        }

        lock (_gate)
        {
            return Read().TryGetValue(id, out var state) && !state.IsEmpty ? state : null;
        }
    }

    /// <inheritdoc />
    public void Save(string id, WindowPlacementState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (string.IsNullOrWhiteSpace(id) || state.IsEmpty)
        {
            return;
        }

        lock (_gate)
        {
            Read()[id] = state;
            Write();
        }
    }

    private static string DefaultPath(string appName)
    {
        ApplicationNameRules.Validate(appName, nameof(appName));

        // ApplicationData is the per-user folder every platform has; an empty answer is normal on a fresh
        // container, so the temporary folder takes over instead of writing next to the binary.
        var folder = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        if (string.IsNullOrEmpty(folder))
        {
            folder = Path.GetTempPath();
        }

        return Path.Combine(folder, appName, FileName);
    }

    private Dictionary<string, WindowPlacementState> Read()
    {
        if (_states is not null)
        {
            return _states;
        }

        _states = new Dictionary<string, WindowPlacementState>(StringComparer.Ordinal);

        try
        {
            if (File.Exists(_path))
            {
                using var stream = File.OpenRead(_path);
                var file = JsonSerializer.Deserialize(stream, WindowPlacementJsonContext.Default.WindowPlacementFile);

                if (file?.Windows is not null)
                {
                    foreach (var pair in file.Windows)
                    {
                        _states[pair.Key] = pair.Value;
                    }
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            // No access or a broken file: work without the saved states.
        }

        return _states;
    }

    private void Write()
    {
        try
        {
            var folder = Path.GetDirectoryName(_path);

            if (!string.IsNullOrEmpty(folder))
            {
                Directory.CreateDirectory(folder);
            }

            // Write to a temporary file and swap in the finished one: an interrupted write leaves no broken JSON.
            var temporary = _path + TemporarySuffix;
            var file = new WindowPlacementFile { Windows = _states! };

            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, file, WindowPlacementJsonContext.Default.WindowPlacementFile);
            }

            File.Move(temporary, _path, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // Saving the window position is not worth an exception: the next run opens the window by default.
        }
    }
}
