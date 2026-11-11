namespace Keel.Attributes;

/// <summary>
/// Implements the member with a backing field and <c>SetProperty</c>, so the notification is raised by
/// the setter and nothing has to poll the value.
/// </summary>
/// <remarks>
/// Two forms are supported. A partial property — <c>[Observable] public partial int Count { get; set; }</c> —
/// needs a <c>partial</c> type and no backing field. A field — <c>[Observable] private int _count = 5;</c> —
/// generates the property <c>Count</c> and keeps the field initializer, which is the form CommunityToolkit
/// users already have.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false, Inherited = false)]
public sealed class ObservableAttribute : Attribute
{
}
