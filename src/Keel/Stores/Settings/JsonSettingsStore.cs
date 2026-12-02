using System.Text.Json;
using System.Text.Json.Serialization;



namespace Keel.Stores.Settings;

/// <summary>
/// <see cref="Keel.Abstractions.Stores.ISettingsStore"/> over any <see cref="Keel.Abstractions.Stores.IAppStorage"/>: every value is a JSON document under
/// <c>settings/</c> of the application data root, so the file and the web heads keep settings the same way.
/// </summary>
internal sealed class JsonSettingsStore : ISettingsStore
{
    private const string SettingsFolder = "settings";

    private readonly IAppStorage _storage;
    private readonly JsonSerializerOptions _options;

    /// <summary>Creates the store over a storage.</summary>
    /// <param name="storage">Storage the documents are kept in.</param>
    /// <param name="context">Source-generated context of the application types, or <c>null</c> for reflection.</param>
    /// <param name="schemaVersion">Version written next to every value.</param>
    internal JsonSettingsStore(IAppStorage storage, JsonSerializerContext? context, int schemaVersion)
    {
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(schemaVersion);

        _storage = storage;
        _options = SettingsJson.CreateOptions(context);
        SchemaVersion = schemaVersion;
    }

    /// <inheritdoc />
    public int SchemaVersion { get; }

    /// <inheritdoc />
    public async ValueTask<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var result = await _storage
          .TryReadTextAsync(AppStorageRoot.AppData, DocumentKey(key), cancellationToken)
          .ConfigureAwait(false);

        if (result.IsUnavailable)
        {
            // A locked or broken file is not a reason to fail startup: the application runs on defaults and
            // the failure reaches the handler instead of disappearing.
            try
            {
                KeelRuntime.UnhandledError?.Invoke(
                  new IOException($"The settings document '{key}' is unavailable."));
            }
            catch (Exception)
            {
                // The sink belongs to the application; a broken sink must not turn a default value into a failure.
            }

            return default;
        }

        return result.Text is { } text
               && SettingsJson.TryRead<T>(text, SchemaVersion, _options, out var value)
          ? value
          : default;
    }

    /// <inheritdoc />
    public ValueTask SetAsync<T>(string key, T? value, CancellationToken cancellationToken = default)
    {
        var text = SettingsJson.Write(value, SchemaVersion, _options);

        return _storage.WriteTextAsync(AppStorageRoot.AppData, DocumentKey(key), text, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      _ = await _storage.DeleteAsync(AppStorageRoot.AppData, DocumentKey(key), cancellationToken).ConfigureAwait(false);

    private static string DocumentKey(string key) => SettingsFolder + "/" + AppStorageKey.Normalize(key) + ".json";
}
