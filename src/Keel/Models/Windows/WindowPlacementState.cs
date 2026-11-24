using System.Text.Json.Serialization;


namespace Keel.Models.Windows;

/// <summary>
/// Saved size and position of one window: what <see cref="Keel.Abstractions.Stores.IWindowPlacementStore"/> keeps between runs.
/// </summary>
public sealed record WindowPlacementState
{
    /// <summary>Left edge of the window in screen coordinates.</summary>
    [JsonPropertyName("left")]
    public double Left { get; init; }

    /// <summary>Top edge of the window in screen coordinates.</summary>
    [JsonPropertyName("top")]
    public double Top { get; init; }

    /// <summary>Width of the window.</summary>
    [JsonPropertyName("width")]
    public double Width { get; init; }

    /// <summary>Height of the window.</summary>
    [JsonPropertyName("height")]
    public double Height { get; init; }

    /// <summary>
    /// True when the state describes a real position, so a zeroed record never moves a window to the corner.
    /// </summary>
    [JsonIgnore]
    public bool IsEmpty => Width <= 0 || Height <= 0;
}
