namespace Keel.Attributes;

/// <summary>
/// Declares that a member depends on the listed sources: when any of them raises
/// <see cref="System.ComponentModel.INotifyPropertyChanged.PropertyChanged"/>, the dependent member is
/// notified as well.
/// </summary>
/// <remarks>
/// The dependency is declared once, on the dependent member, instead of <see cref="NotifyPropertyChangedForAttribute"/>
/// on every source, and it also covers changes made outside a setter. On a computed property the attribute
/// raises <c>PropertyChanged</c> for that property; on a method that also carries
/// <see cref="RelayCommandAttribute"/> it raises <c>CanExecuteChanged</c> on the generated command. On a
/// property with a setter it is accepted but has no effect of its own, because such a property is a source
/// rather than a computed member.
/// </remarks>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class DependsOnAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute for the given sources.
    /// </summary>
    /// <param name="properties">Names of the members this one depends on, as written in source.</param>
    public DependsOnAttribute(params string[] properties)
    {
        ArgumentNullException.ThrowIfNull(properties);

        Properties = properties;
    }

    /// <summary>
    /// Names of the members this one depends on.
    /// </summary>
    public IReadOnlyList<string> Properties { get; }
}
