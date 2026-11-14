using System.Diagnostics.CodeAnalysis;
using Keel.ViewModels;

namespace Keel.Abstractions;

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
      where TDialog : DialogViewModel<TResult>;
}
