namespace Keel.Abstractions.Views;

/// <summary>
/// Draws one dialog and completes when it is closed. The platform layer implements it: Avalonia creates a
/// window around the view model, a test creates nothing and answers directly.
/// </summary>
public interface IDialogHost
{
    /// <summary>
    /// Shows <paramref name="dialog"/> until its result is set.
    /// </summary>
    Task ShowAsync(object dialog, CancellationToken cancellationToken);
}
