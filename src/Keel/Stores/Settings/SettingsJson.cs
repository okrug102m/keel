using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;


namespace Keel.Stores.Settings;

/// <summary>
/// The document an <c>ISettingsStore</c> keeps: a schema version next to the value, so a value of another
/// shape is read as absent instead of as a half-correct object.
/// </summary>
internal static class SettingsJson
{
    private const string SchemaName = "schema";
    private const string ValueName = "value";

    /// <summary>
    /// Options of the store: the context of the application when it has one, reflection over its own types
    /// otherwise.
    /// </summary>
    /// <param name="context">Source-generated context of the application types, or <c>null</c>.</param>
    /// <returns>Options that resolve the types the store is asked for.</returns>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "A store without a context serializes the application's own types; a trimmed or AOT app passes its JsonSerializerContext and never takes this path.")]
    [UnconditionalSuppressMessage(
      "Aot",
      "IL3050",
      Justification = "A store without a context serializes the application's own types; a trimmed or AOT app passes its JsonSerializerContext and never takes this path.")]
    internal static JsonSerializerOptions CreateOptions(JsonSerializerContext? context)
    {
        var options = context is null
          ? new JsonSerializerOptions()
          : new JsonSerializerOptions(context.Options);

        options.TypeInfoResolver = context is null ? new DefaultJsonTypeInfoResolver() : context;
        options.WriteIndented = false;

        return options;
    }

    /// <summary>
    /// Serializes a value into the envelope of the store.
    /// </summary>
    /// <typeparam name="T">Type of the value.</typeparam>
    /// <param name="value">Value to store.</param>
    /// <param name="schemaVersion">Version written next to the value.</param>
    /// <param name="options">Options of the store.</param>
    /// <returns>JSON text of the document.</returns>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "The type comes from the application; a trimmed or AOT app passes its JsonSerializerContext.")]
    [UnconditionalSuppressMessage(
      "Aot",
      "IL3050",
      Justification = "The type comes from the application; a trimmed or AOT app passes its JsonSerializerContext.")]
    internal static string Write<T>(T? value, int schemaVersion, JsonSerializerOptions options)
    {
        using var buffer = new MemoryStream();

        using (var writer = new Utf8JsonWriter(buffer))
        {
            writer.WriteStartObject();
            writer.WriteNumber(SchemaName, schemaVersion);
            writer.WritePropertyName(ValueName);
            if (value is null)
            {
                writer.WriteNullValue();
            }
            else
            {
                JsonSerializer.Serialize(writer, value, options.GetTypeInfo<T>());
            }
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>
    /// Reads a document of the store.
    /// </summary>
    /// <typeparam name="T">Type the value is deserialized to.</typeparam>
    /// <param name="text">Text of the document.</param>
    /// <param name="schemaVersion">Version the store understands.</param>
    /// <param name="options">Options of the store.</param>
    /// <param name="value">The value, or <c>default</c>.</param>
    /// <returns><c>true</c> when the document belongs to this version and holds a readable value.</returns>
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "The type comes from the application; a trimmed or AOT app passes its JsonSerializerContext.")]
    [UnconditionalSuppressMessage(
      "Aot",
      "IL3050",
      Justification = "The type comes from the application; a trimmed or AOT app passes its JsonSerializerContext.")]
    internal static bool TryRead<T>(string text, int schemaVersion, JsonSerializerOptions options, out T? value)
    {
        value = default;

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object
              || !root.TryGetProperty(SchemaName, out var schema)
              || !schema.TryGetInt32(out var version)
              || version != schemaVersion
              || !root.TryGetProperty(ValueName, out var element))
            {
                return false;
            }

            // A document with null inside is what a null value was written as; reading it gives default.
            if (element.ValueKind == JsonValueKind.Null)
            {
                return true;
            }

            value = element.Deserialize(options.GetTypeInfo<T>());

            return true;
        }
        catch (Exception exception) when (exception is JsonException or NotSupportedException or InvalidOperationException)
        {
            // A broken document and a type the options cannot map are both "no value yet".
            return false;
        }
    }
}
