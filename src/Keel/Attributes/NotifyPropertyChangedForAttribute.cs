namespace Keel.Attributes;

/// <summary>
/// Raises <c>PropertyChanged</c> for another property when the annotated one changes: a property computed
/// from it, so the getter stays a one-liner.
/// </summary>
/// <example>
/// <code>
/// [Observable]
/// [NotifyPropertyChangedFor(nameof(IsEmpty))]
/// public partial int Count { get; set; }
///
/// public bool IsEmpty => Count == 0;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = false)]
public sealed class NotifyPropertyChangedForAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute for <paramref name="propertyName"/>; pass <c>nameof(Property)</c>.
    /// </summary>
    public NotifyPropertyChangedForAttribute(string propertyName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(propertyName);

        PropertyName = propertyName;
    }

    /// <summary>
    /// Name of the property whose notification is raised.
    /// </summary>
    public string PropertyName { get; }
}
