namespace Keel.Attributes;

/// <summary>
/// Implements the property with a backing field and <c>SetProperty</c>, so the notification is raised
/// by the setter and nothing has to poll the value.
/// </summary>
/// <remarks>
/// The property must be declared as <c>public partial T Name { get; set; }</c> and the containing type
/// must be <c>partial</c>; <c>Keel.Generators</c> writes the implementation part at compile time.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
public sealed class ObservableAttribute : Attribute
{
}
