namespace Keel.Abstractions.Models;

/// <summary>
/// Screen that takes part in navigation: receives the parameter it was opened with, learns when it goes
/// away and gets the result of the screen that was closed on top of it.
/// </summary>
public interface INavigationAware
{
    /// <summary>
    /// Called when the screen becomes current, before <see cref="Keel.Abstractions.Models.IManagedObject.OnCreated"/>; the
    /// parameter is what <see cref="Keel.Abstractions.Services.INavigationService.NavigateToAsync{T}"/> received, <c>null</c> when none
    /// was passed.
    /// </summary>
    void OnNavigatedTo(object? parameter);

    /// <summary>
    /// Called when the screen stops being current: it is either paused (kept on the stack) or destroyed.
    /// </summary>
    void OnNavigatedFrom();

    /// <summary>
    /// Called on the screen that becomes current again after <see cref="Keel.Abstractions.Services.INavigationService.Back()"/>, with the
    /// result the closed screen passed; <c>null</c> when it passed nothing.
    /// </summary>
    void OnNavigatedBack(object? result);
}
