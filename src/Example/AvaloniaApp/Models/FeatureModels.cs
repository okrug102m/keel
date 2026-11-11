namespace AvaloniaApp.Models;

/// <summary>
/// Message used by the gallery to demonstrate the global event channel.
/// </summary>
public sealed record FeatureMessage(int Value);

/// <summary>
/// Request/response pair used by the gallery.
/// </summary>
public sealed record FeatureRequest(string Text);

/// <summary>
/// Enum used by the converters and the data triggers.
/// </summary>
public enum FeatureMode
{
    Basic,
    Advanced,
}
