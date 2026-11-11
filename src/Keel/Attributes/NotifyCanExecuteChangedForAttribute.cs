namespace Keel.Attributes;

/// <summary>
/// Calls <c>NotifyCanExecuteChanged()</c> on a command when the annotated member changes, so a command that
/// depends on this value is re-evaluated without a manual call in every setter.
/// </summary>
/// <example>
/// <code>
/// [Observable]
/// [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
/// public partial string? Name { get; set; }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = true, Inherited = false)]
public sealed class NotifyCanExecuteChangedForAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute for <paramref name="commandName"/>; pass <c>nameof(SaveCommand)</c>.
    /// </summary>
    public NotifyCanExecuteChangedForAttribute(string commandName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(commandName);

        CommandName = commandName;
    }

    /// <summary>
    /// Name of the command property to notify.
    /// </summary>
    public string CommandName { get; }
}
