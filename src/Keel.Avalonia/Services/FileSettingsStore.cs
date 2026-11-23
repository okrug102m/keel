using System.Text.Json.Serialization;
using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="ISettingsStore"/> over the folders of the application: a value is a JSON document under
/// <c>settings/</c> of <see cref="AppStorageRoot.AppData"/>, written atomically and readable only by its owner.
/// </summary>
/// <remarks>
/// A missing document, a document broken by a half-written disk and a document of another schema version are
/// all read as <see cref="ISettingsStore.GetAsync{T}"/> answering <c>default</c>.
/// </remarks>
public sealed class FileSettingsStore : ISettingsStore, IKeelDefault
{
    private readonly JsonSettingsStore _store;

    /// <summary>Creates the store over a storage.</summary>
    /// <param name="storage">Storage the documents are kept in.</param>
    /// <param name="context">
    /// Source-generated context of the application types. A trimmed or NativeAOT application passes it, so no
    /// reflection is needed; <c>null</c> lets the store serialize the application types by reflection.
    /// </param>
    /// <param name="schemaVersion">Version written next to every value; <c>1</c> by default.</param>
    public FileSettingsStore(IAppStorage storage, JsonSerializerContext? context = null, int schemaVersion = 1)
    {
        _store = new JsonSettingsStore(storage, context, schemaVersion);
    }

    /// <inheritdoc />
    public int SchemaVersion => _store.SchemaVersion;

    /// <inheritdoc />
    public ValueTask<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) =>
      _store.GetAsync<T>(key, cancellationToken);

    /// <inheritdoc />
    public ValueTask SetAsync<T>(string key, T? value, CancellationToken cancellationToken = default) =>
      _store.SetAsync(key, value, cancellationToken);

    /// <inheritdoc />
    public ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default) =>
      _store.RemoveAsync(key, cancellationToken);
}
