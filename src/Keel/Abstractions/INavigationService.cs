namespace Keel.Abstractions;

/// <summary>
/// Stack-based navigation between <see cref="IViewModel"/> screens.
/// </summary>
public interface INavigationService
{
    /// <summary>
    /// Raised after a screen becomes current.
    /// </summary>
    event Action<IViewModel>? Navigated;

    /// <summary>
    /// True when <see cref="Back"/> has a screen to return to.
    /// </summary>
    bool CanGoBack { get; }

    /// <summary>
    /// Navigates to <typeparamref name="T"/>. When <paramref name="saveHistory"/> is false the whole
    /// history is destroyed; when it is true the current screen is paused and kept on the stack.
    /// </summary>
    void NavigateTo<T>(bool saveHistory = false) where T : IViewModel;

    /// <summary>
    /// Destroys the current screen and resumes the previous one.
    /// </summary>
    /// <exception cref="InvalidOperationException">There is no previous screen.</exception>
    void Back();
}
