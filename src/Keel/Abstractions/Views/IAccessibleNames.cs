namespace Keel.Abstractions.Views;

/// <summary>
/// Answers how a screen reader names the members of an object, which is what a control needs to label its editor
/// without duplicating the caption in the markup.
/// </summary>
/// <remarks>
/// The generated implementation is a <c>switch</c> over the names of the annotated properties, so a trimmed or
/// NativeAOT application answers without a dictionary and without reflection. A view model that does not
/// implement this interface is still usable: the control falls back to its caption.
/// </remarks>
public interface IAccessibleNames
{
    /// <summary>Name of <paramref name="member"/> for a screen reader.</summary>
    /// <param name="member">Property of the object, as the bindings name it.</param>
    /// <returns>The announced name, or <c>null</c> when the member has none.</returns>
    string? NameFor(string member);
}
