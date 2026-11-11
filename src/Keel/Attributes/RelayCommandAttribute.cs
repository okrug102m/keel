namespace Keel.Attributes;

/// <summary>
/// Turns a parameterless method into a <c>RelayCommand</c> or <c>AsyncRelayCommand</c> property:
/// <c>Start()</c> becomes <c>StartCommand</c>, <c>RefreshAsync()</c> becomes <c>RefreshCommand</c>.
/// </summary>
/// <remarks>
/// The containing type must be <c>partial</c>; <c>Keel.Generators</c> writes the property at compile time.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class RelayCommandAttribute : Attribute
{
    /// <summary>
    /// Name of a parameterless <c>bool</c> member used as <c>CanExecute</c>.
    /// </summary>
    public string? CanExecute { get; set; }
}
