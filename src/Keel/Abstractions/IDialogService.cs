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

/// <summary>
/// Draws one dialog and completes when it is closed. The platform layer implements it: WPF and Avalonia
/// create a window around the view model, a test creates nothing and answers directly.
/// </summary>
public interface IDialogHost
{
    /// <summary>
    /// Shows <paramref name="dialog"/> until its result is set.
    /// </summary>
    Task ShowAsync(object dialog, CancellationToken cancellationToken);
}
