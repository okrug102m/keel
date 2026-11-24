namespace Keel.Attributes;

/// <summary>
/// Generates an Avalonia <c>StyledProperty</c> and the partial property implementation:
/// <code>
/// [StyledProperty(DefaultValue = 18d, AffectsMeasure = true, Changed = nameof(OnFontSizeChanged))]
/// public partial double FontSize { get; set; }
/// </code>
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class StyledPropertyAttribute : Attribute
{
    /// <summary>
    /// Default value of the property; without it the default of the property type is used.
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Value inherited from the logical parent, for example a font size.
    /// </summary>
    public bool Inherits { get; set; }

    /// <summary>
    /// Name of the instance method called when the property changes; it takes
    /// <c>AvaloniaPropertyChangedEventArgs</c>.
    /// </summary>
    public string? Changed { get; set; }

    /// <summary>
    /// Name of the static method that coerces the value; it takes
    /// <c>AvaloniaObject</c> and the value and returns the value.
    /// </summary>
    public string? Coerce { get; set; }

    /// <summary>
    /// Invalidate the visual when the property changes.
    /// </summary>
    public bool AffectsRender { get; set; }

    /// <summary>
    /// Invalidate the measure when the property changes.
    /// </summary>
    public bool AffectsMeasure { get; set; }
}
