namespace Keel.Abstractions.Models;

/// <summary>
/// A dialog view model that exposes its result as a task. The platform host watches it and closes the
/// window when the task completes, so a dialog closes itself with <c>Close(value)</c> and nothing else
/// has to know about the window.
/// </summary>
public interface IDialogResultSource
{
    /// <summary>
    /// Completes when the dialog closes; the value carries the typed result.
    /// </summary>
    Task Result { get; }

    /// <summary>
    /// The same task with the result boxed, which is how a dialog opened by a type known at run time — its
    /// route, a menu entry — hands the value back to a caller that cannot name <c>TResult</c>.
    /// </summary>
    Task<object?> BoxedResult { get; }
}
