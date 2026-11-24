namespace Keel.Attributes;

/// <summary>
/// Generates an Avalonia <c>AttachedProperty</c> and the <c>GetXxx</c>/<c>SetXxx</c> pair from a declaration
/// such as <c>[AttachedProperty] public static partial bool GetIsSpinning(AvaloniaObject target);</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class AttachedPropertyAttribute : Attribute
{
    /// <summary>
    /// Default value of the property.
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Value inherited from the logical parent.
    /// </summary>
    public bool Inherits { get; set; }

    /// <summary>
    /// Name of the static method called when the property changes; it takes
    /// <c>AvaloniaObject</c>, the old and the new value.
    /// </summary>
    public string? Changed { get; set; }

    /// <summary>
    /// Type the property is attached to; <c>Control</c> by default. Set it to
    /// <c>typeof(Visual)</c> or <c>typeof(AvaloniaObject)</c> when every element can carry the property.
    /// </summary>
    public Type? Host { get; set; }
}
