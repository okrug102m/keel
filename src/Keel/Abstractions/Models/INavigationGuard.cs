namespace Keel.Abstractions.Models;

/// <summary>
/// Screen that can refuse to be left, for example because it holds unsaved changes. Navigation asks it
/// before the screen is paused or destroyed and keeps the stack untouched when the answer is <c>false</c>.
/// </summary>
/// <remarks>
/// The question is asked before the screen changes state, so a refusal leaves it exactly as it was: not
/// paused, not destroyed, still current. <see cref="Keel.Abstractions.Services.INavigationService.BackAsync"/> and
/// <see cref="Keel.Abstractions.Services.INavigationService.NavigateToAsync{T}"/> await the answer. The synchronous <c>Back</c>,
/// <c>NavigateTo</c> and <c>NavigateToCached</c> wait for an answer that arrives without suspending and
/// otherwise return at once, leaving the decision and the navigation to finish in the background.
/// </remarks>
/// <example>
/// <code>
/// public sealed partial class EditorViewModel : ViewModel, INavigationGuard
/// {
///     [Observable]
///     public partial bool IsDirty { get; set; }
///
///     public Task&lt;bool&gt; CanLeaveAsync(CancellationToken cancellationToken = default) =&gt;
///         dialogs.ConfirmDiscardAsync(cancellationToken);
/// }
/// </code>
/// </example>
public interface INavigationGuard
{
    /// <summary>
    /// Asks whether the screen may be left.
    /// </summary>
    /// <param name="cancellationToken">Token of the navigation that asks.</param>
    /// <returns><c>true</c> to continue; <c>false</c> keeps the screen and cancels the navigation.</returns>
    Task<bool> CanLeaveAsync(CancellationToken cancellationToken = default);
}
