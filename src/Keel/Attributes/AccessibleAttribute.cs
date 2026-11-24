namespace Keel.Attributes;

/// <summary>
/// The name a screen reader announces for the member, for example <c>[Accessible("Order number")]</c>.
/// </summary>
/// <remarks>
/// The generator of the assembly implements <see cref="Keel.Abstractions.Views.IAccessibleNames"/> on the view model,
/// so the control asks the data context instead of holding a second copy of the caption. One value therefore
/// names the row, the input and the utterance.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class AccessibleAttribute : Attribute
{
    /// <summary>Names the member for a screen reader.</summary>
    /// <param name="name">Text a screen reader announces.</param>
    public AccessibleAttribute(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Name = name;
    }

    /// <summary>Text a screen reader announces.</summary>
    public string Name { get; }
}
