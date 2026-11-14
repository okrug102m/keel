namespace Keel.Attributes;

/// <summary>
/// Generates an Avalonia <c>DirectProperty</c>: a property backed by a field of the control, cheaper than a
/// styled property when the value is read often and styled rarely.
/// </summary>
[AttributeUsage(AttributeTargets.Property, Inherited = false)]
public sealed class DirectPropertyAttribute : Attribute
{
    /// <summary>
    /// Name of the instance method called when the property changes.
    /// </summary>
    public string? Changed { get; set; }
}
