namespace Keel.Abstractions;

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
}
