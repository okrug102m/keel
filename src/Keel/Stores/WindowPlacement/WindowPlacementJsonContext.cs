using System.Text.Json.Serialization;


namespace Keel.Stores.WindowPlacement;

/// <summary>
/// Source-generated serialization of the placement file, so the store works in a trimmed or AOT application
/// without reflection over the types it writes.
/// </summary>
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(WindowPlacementFile))]
internal sealed partial class WindowPlacementJsonContext : JsonSerializerContext
{
}
