using Keel.Attributes;
using Keel.Models;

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

/// <summary>
/// Row with its own state: the screen counter follows it while the row is in the collection.
/// </summary>
public partial class SelectableRow : BindableBase
{
    /// <summary>Text of the row.</summary>
    [Observable]
    public partial string? Name { get; set; }

    /// <summary>Whether the row is picked.</summary>
    [Observable]
    public partial bool IsSelected { get; set; }
}
