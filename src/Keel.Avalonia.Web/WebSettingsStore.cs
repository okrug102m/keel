using System.Text.Json.Serialization;
using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="ISettingsStore"/> over the storage of the page: a value is a JSON document under
/// <c>settings/</c> of <see cref="AppStorageRoot.AppData"/>, which is an entry of localStorage.
/// </summary>
/// <remarks>
/// The documents have the same shape as the ones of <see cref="FileSettingsStore"/>, so an application that
/// exports settings on the desktop reads them in a page. A private window answers <c>default</c> for every
/// key and forgets every write.
/// </remarks>
public sealed class WebSettingsStore : ISettingsStore, IKeelDefault
{
    private readonly JsonSettingsStore _store;

    /// <summary>Creates the store over a storage.</summary>
    /// <param name="storage">Storage the documents are kept in, usually <see cref="WebAppStorage"/>.</param>
    /// <param name="context">
    /// Source-generated context of the application types. A trimmed or NativeAOT application passes it, so no
    /// reflection is needed; <c>null</c> lets the store serialize the application types by reflection.
    /// </param>
    /// <param name="schemaVersion">Version written next to every value; <c>1</c> by default.</param>
    public WebSettingsStore(IAppStorage storage, JsonSerializerContext? context = null, int schemaVersion = 1)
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
