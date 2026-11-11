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
    /// True when <see cref="Back()"/> has a screen to return to.
    /// </summary>
    bool CanGoBack { get; }

    /// <summary>
    /// Navigates to <typeparamref name="T"/>. When <paramref name="saveHistory"/> is false the whole
    /// history is destroyed; when it is true the current screen is paused and kept on the stack.
    /// </summary>
    void NavigateTo<T>(bool saveHistory = false) where T : IViewModel;

    /// <summary>
    /// Navigates to <typeparamref name="T"/> and passes <paramref name="parameter"/> to
    /// <see cref="INavigationAware.OnNavigatedTo"/>. An implementation that ignores parameters keeps the
    /// previous behaviour through the default implementation.
    /// </summary>
    void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        NavigateTo<T>(saveHistory);
    }

    /// <summary>
    /// Navigates and waits for <see cref="IManagedLifeTimeObject.OnCreatedAsync"/> of the new screen.
    /// </summary>
    Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        NavigateTo<T>(parameter, saveHistory);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Destroys the current screen and resumes the previous one.
    /// </summary>
    void Back();

    /// <summary>
    /// Destroys the current screen and passes <paramref name="result"/> to
    /// <see cref="INavigationAware.OnNavigatedBack"/> of the screen that becomes current again.
    /// </summary>
    void Back(object? result)
    {
        Back();
    }

    /// <summary>
    /// Destroys the current screen and waits for the pause and destroy hooks of the closed screen.
    /// </summary>
    Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        Back(result);
        return Task.CompletedTask;
    }
}
