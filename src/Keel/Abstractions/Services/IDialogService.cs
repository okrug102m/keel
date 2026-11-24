using System.Diagnostics.CodeAnalysis;


namespace Keel.Abstractions.Services;

/// <summary>
/// Shows a dialog and returns its typed result, so the caller never reads a shared field after showing.
/// </summary>
/// <example>
/// <code>
/// var result = await dialogs.ShowAsync&lt;NameDialog, string&gt;();
///
/// if (result != null)
/// {
///     Name = result;
/// }
/// </code>
/// </example>
public interface IDialogService
{
    /// <summary>
    /// Creates <typeparamref name="TDialog"/>, shows it and returns its result; <c>null</c> when the dialog
    /// was cancelled or the caller cancelled the wait.
    /// </summary>
    Task<TResult?> ShowAsync<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] TDialog, TResult>(
      CancellationToken cancellationToken = default)
      where TDialog : IViewModel, IDialogResultSource<TResult>;

    /// <summary>
    /// Shows a dialog whose type is known at run time and returns its result boxed; <c>null</c> when the dialog
    /// was cancelled, produced no result, or the caller cancelled the wait.
    /// </summary>
    /// <param name="dialogType">Dialog to show, a <c>DialogViewModel&lt;TResult&gt;</c>.</param>
    /// <param name="cancellationToken">Cancels the wait and closes the dialog.</param>
    Task<object?> ShowAsync(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type dialogType,
      CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("This dialog service shows only typed dialogs.");

    /// <summary>
    /// Shows the dialog declared with <c>[Dialog]</c> under <paramref name="route"/> and returns its result
    /// boxed; <c>null</c> when the route is unknown or the dialog was cancelled.
    /// </summary>
    /// <param name="route">Route text, exactly as the attribute declares it.</param>
    /// <param name="cancellationToken">Cancels the wait and closes the dialog.</param>
    Task<object?> ShowAsync(string route, CancellationToken cancellationToken = default) =>
      throw new NotSupportedException("This dialog service keeps no dialog routes.");
}
