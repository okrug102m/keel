using Avalonia.Styling;

namespace Keel.Triggers;

/// <summary>
/// A style plus the condition it belongs to: <c>When.Style</c> and the other triggers take it, read
/// <see cref="Condition"/> themselves and apply the setters only while the condition holds.
/// </summary>
public sealed class ConditionalStyle : Style
{
    /// <summary>
    /// Condition evaluated by the trigger that owns the style; the trigger itself reads the same value from
    /// its own attached property, this one exists so the XAML shows condition and setters together.
    /// </summary>
    public object? Condition { get; set; }
}
