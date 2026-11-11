namespace Keel.Attributes;

/// <summary>
/// Generates a WPF <see cref="System.Windows.DependencyProperty"/> from a partial property:
/// <code>
/// [DependencyProperty(DefaultValue = 18, BindsTwoWayByDefault = true, Changed = nameof(OnFontSizeChanged))]
/// public partial double FontSize { get; set; }
/// </code>
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class DependencyPropertyAttribute : Attribute
{
    /// <summary>
    /// Default value of the property; without it the default of the property type is used.
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Name of the static method called when the property changes; it takes
    /// <see cref="System.Windows.DependencyObject"/> and
    /// <see cref="System.Windows.DependencyPropertyChangedEventArgs"/>.
    /// </summary>
    public string? Changed { get; set; }

    /// <summary>
    /// Name of the static method that coerces the value; it takes
    /// <see cref="System.Windows.DependencyObject"/> and the value and returns the value.
    /// </summary>
    public string? Coerce { get; set; }

    /// <summary>
    /// Binding defaults to two-way, as a text box needs.
    /// </summary>
    public bool BindsTwoWayByDefault { get; set; }

    /// <summary>
    /// Value inherited from the parent element, for example a font size.
    /// </summary>
    public bool Inherits { get; set; }

    /// <summary>
    /// Invalidate the visual when the property changes.
    /// </summary>
    public bool AffectsRender { get; set; }

    /// <summary>
    /// Invalidate the measure when the property changes.
    /// </summary>
    public bool AffectsMeasure { get; set; }
}

/// <summary>
/// Generates an attached WPF property and the <c>GetXxx</c>/<c>SetXxx</c> pair from a declaration such as
/// <c>[AttachedProperty] public static partial bool GetIsSpinning(DependencyObject target);</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Method, Inherited = false)]
public sealed class AttachedPropertyAttribute : Attribute
{
    /// <summary>
    /// Default value of the property.
    /// </summary>
    public object? DefaultValue { get; set; }

    /// <summary>
    /// Name of the static method called when the property changes; it takes
    /// <see cref="System.Windows.DependencyObject"/> and
    /// <see cref="System.Windows.DependencyPropertyChangedEventArgs"/>.
    /// </summary>
    public string? Changed { get; set; }

    /// <summary>
    /// Value inherited from the parent element.
    /// </summary>
    public bool Inherits { get; set; }
}
