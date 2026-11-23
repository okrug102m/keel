
namespace Keel.Attributes;

/// <summary>
/// Turns a method into a command property: <c>Start()</c> becomes <c>StartCommand</c>,
/// <c>RefreshAsync()</c> becomes <c>RefreshCommand</c>.
/// </summary>
/// <remarks>
/// Supported shapes: no parameter or one parameter, plus an optional trailing
/// <see cref="System.Threading.CancellationToken"/>; return <c>void</c>, <c>Task</c>, <c>Task&lt;T&gt;</c>,
/// <c>ValueTask</c> or <c>ValueTask&lt;T&gt;</c>. A method that returns a task gets an
/// <c>AsyncRelayCommand</c>, a method that returns nothing gets a <c>RelayCommand</c>.
/// The containing type must be <c>partial</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = false)]
public sealed class CommandAttribute : Attribute
{
    /// <summary>
    /// Name of the <c>bool</c> member used as <c>CanExecute</c>: a property, a parameterless method or, for a
    /// command with a parameter, a method that takes the same parameter.
    /// </summary>
    public string? CanExecute { get; set; }

    /// <summary>
    /// When true, a call made while the command is running starts another execution instead of being
    /// ignored. Asynchronous commands only.
    /// </summary>
    public bool AllowConcurrent { get; set; }

    /// <summary>
    /// When true, a failed execution leaves the task faulted instead of only being reported through
    /// <c>ExecutionFailed</c>. Asynchronous commands only.
    /// </summary>
    public bool RethrowOnTask { get; set; }

    /// <summary>
    /// When true, a second command named <c>&lt;Name&gt;CancelCommand</c> is generated next to the first one
    /// and cancels the running execution. Asynchronous commands only.
    /// </summary>
    public bool WithCancelCommand { get; set; }

    /// <summary>
    /// When true the generated <c>CanExecute</c> also requires the view model to have no validation errors,
    /// and the command re-evaluates itself whenever <c>ErrorsChanged</c> is raised. The containing type has
    /// to implement <see cref="System.ComponentModel.INotifyDataErrorInfo"/>, which
    /// <c>ValidatableBase</c> already does.
    /// </summary>
    public bool RequiresValid { get; set; }
}
