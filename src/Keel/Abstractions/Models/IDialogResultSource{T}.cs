namespace Keel.Abstractions.Models;

/// <summary>
/// Typed form of <see cref="Keel.Abstractions.Models.IDialogResultSource"/>: what <c>IWindowService.ShowDialogAsync&lt;TResult&gt;</c>
/// reads, so the result comes back without reflection over the view model.
/// </summary>
/// <typeparam name="TResult">Type the caller receives.</typeparam>
public interface IDialogResultSource<TResult> : IDialogResultSource
{
    /// <summary>
    /// Completes when the dialog closes; <c>null</c> when it was dismissed without a result.
    /// </summary>
    new Task<TResult?> Result { get; }
}
