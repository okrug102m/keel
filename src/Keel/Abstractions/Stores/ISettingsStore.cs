namespace Keel.Abstractions.Stores;

/// <summary>
/// Settings of the application: values of any type kept as JSON under a key, so a model does not have to
/// read, write and deserialize a file itself.
/// </summary>
/// <remarks>
/// <para>
/// A missing key, a file that was deleted, a broken JSON document and a document written by another schema
/// version all give the same answer: the default value of the type. None of them is an exception, because a
/// setting that cannot be read is a setting the application does not have yet.
/// </para>
/// <para>
/// A value is stored together with the schema version of the store. When the application changes the shape of
/// a value, it raises the version, and the old documents are read as absent instead of as a half-correct value.
/// </para>
/// <para>
/// A value the serializer of the store cannot handle is an error of the application type, not of the storage,
/// and is the one failure a write raises. Everything the file system or the page refuses is silent.
/// </para>
/// <para>
/// A document that exists but cannot be read is answered as <c>default</c> and reported once to
/// <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>: the application starts on its defaults, and the
/// problem is visible instead of disappearing.
/// </para>
/// </remarks>
public interface ISettingsStore
{
    /// <summary>
    /// Version of the stored documents. A document with another version is read as absent, so a change of the
    /// shape of a value does not need a migration: the application writes the new shape over the old one.
    /// </summary>
    int SchemaVersion { get; }

    /// <summary>
    /// Reads the value stored under the key.
    /// </summary>
    /// <typeparam name="T">Type the value is deserialized to.</typeparam>
    /// <param name="key">Key the application chose; folders inside it are allowed.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    /// <returns>The value, or <c>default</c> when the key is absent, unreadable, broken or of another version.</returns>
    ValueTask<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes the value under the key, replacing what was there. A <c>null</c> value is stored as a document
    /// with a <c>null</c> inside; reading it gives <c>default</c>.
    /// </summary>
    /// <typeparam name="T">Type the value is serialized from.</typeparam>
    /// <param name="key">Key the application chose.</param>
    /// <param name="value">Value to store.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    ValueTask SetAsync<T>(string key, T? value, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the value stored under the key; an unknown key is not an error.
    /// </summary>
    /// <param name="key">Key the application chose.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default);
}
