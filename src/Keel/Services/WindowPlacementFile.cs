using System.Text.Json.Serialization;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Content of the placement file: the saved states by window identity. A wrapper instead of a bare dictionary
/// leaves room for the format to grow without breaking the files already written.
/// </summary>
internal sealed record WindowPlacementFile
{
    /// <summary>
    /// Saved states, keyed by <see cref="WindowOptions.Id"/>.
    /// </summary>
    [JsonPropertyName("windows")]
    public Dictionary<string, WindowPlacementState> Windows { get; init; } = new(StringComparer.Ordinal);
}
