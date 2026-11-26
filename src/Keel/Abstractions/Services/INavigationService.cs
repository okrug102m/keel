namespace Keel.Abstractions.Services;

/// <summary>
/// Stack-based navigation between <see cref="Keel.Abstractions.Models.IViewModel"/> screens.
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
    /// Goes back one step and reports whether it happened, which is what a system back gesture needs: nothing
    /// to go back to is a normal answer, not an exception.
    /// </summary>
    /// <returns><c>true</c> when a screen was closed; <c>false</c> when there was nothing to close.</returns>
    bool TryGoBack()
    {
        if (!CanGoBack)
        {
            return false;
        }

        Back();
        return true;
    }

    /// <summary>
    /// Screen that is shown now, or <c>null</c> when nothing has been navigated to yet.
    /// </summary>
    IViewModel? Current => null;

    /// <summary>
    /// Creates an independent stack over the same container: its own history, its own screen scopes and its
    /// own cache. The root stack is not touched, which is what a shell with a permanent rail and a work area
    /// needs.
    /// </summary>
    /// <returns>A new stack; the default implementation returns this instance.</returns>
    /// <remarks>
    /// The nested stack follows the screen that created it: pausing that screen pauses the current screen of
    /// the nested one, resuming resumes it, and destroying the screen destroys the whole nested stack.
    /// </remarks>
    INavigationService CreateScope() => this;

    /// <summary>
    /// Navigates to <typeparamref name="T"/>. When <paramref name="saveHistory"/> is false the whole
    /// history is destroyed; when it is true the current screen is paused and kept on the stack.
    /// </summary>
    void NavigateTo<T>(bool saveHistory = false) where T : IViewModel;

    /// <summary>
    /// Navigates to <typeparamref name="T"/> and passes <paramref name="parameter"/> to
    /// <see cref="Keel.Abstractions.Models.INavigationAware.OnNavigatedTo"/>. An implementation that ignores parameters keeps the
    /// previous behaviour through the default implementation.
    /// </summary>
    void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        NavigateTo<T>(saveHistory);
    }

    /// <summary>
    /// Navigates and waits for <see cref="Keel.Abstractions.Models.IManagedLifetimeObject.OnCreatedAsync"/> of the new screen.
    /// </summary>
    /// <remarks>
    /// A stack runs one operation at a time: a call made while another navigation, <see cref="BackAsync"/> or a
    /// cached navigation is still running waits for it instead of being dropped or applied in the middle of it.
    /// The wait is asynchronous, so the calling thread stays free.
    /// </remarks>
    Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        NavigateTo<T>(parameter, saveHistory);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Navigates to the screen declared with <c>[Route]</c>.
    /// </summary>
    /// <param name="route">Route text, exactly as the attribute declares it.</param>
    /// <param name="parameter">Value the screen receives in <c>OnNavigatedTo</c>.</param>
    /// <param name="saveHistory">Whether the current screen stays on the stack, paused.</param>
    /// <param name="cancellationToken">Cancels the call before the screen is created.</param>
    /// <returns>
    /// <c>true</c> when the stack moved; <c>false</c> when the route is unknown or the current screen refused to
    /// leave. A stack that keeps no routes answers <c>false</c> through this default implementation.
    /// </returns>
    Task<bool> NavigateToAsync(
      string route,
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) => Task.FromResult(false);

    /// <summary>
    /// Destroys the current screen and resumes the previous one. The call never blocks: it finishes before
    /// returning when every hook completes without suspending, otherwise the operation continues on its own;
    /// await <see cref="BackAsync"/> when the outcome matters.
    /// </summary>
    void Back();

    /// <summary>
    /// Destroys the current screen and passes <paramref name="result"/> to
    /// <see cref="Keel.Abstractions.Models.INavigationAware.OnNavigatedBack"/> of the screen that becomes current again.
    /// </summary>
    void Back(object? result)
    {
        Back();
    }

    /// <summary>
    /// Destroys the current screen and waits for the pause and destroy hooks of the closed screen.
    /// </summary>
    /// <remarks>
    /// Follows the same rule as <see cref="NavigateToAsync{T}"/>: a call made while another operation of the
    /// stack is still running waits for it and is not dropped.
    /// </remarks>
    Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        Back(result);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Navigates to <typeparamref name="T"/> and keeps the instance: the next call to the same type returns
    /// the same screen with its state, without <c>OnCreated</c> and without losing the draft or the scroll.
    /// </summary>
    /// <param name="parameter">Passed to <see cref="Keel.Abstractions.Models.INavigationAware.OnNavigatedTo"/> of a new screen only.</param>
    /// <remarks>
    /// The cache key is the screen type, so two screens of one type with different data are fragments, not
    /// cached screens. A cached screen is never destroyed by <see cref="Back()"/> or by a navigation that
    /// drops the history; <see cref="RemoveCached{T}"/> and <see cref="ClearCache"/> are the ways to free it.
    /// </remarks>
    void NavigateToCached<T>(object? parameter = null) where T : IViewModel
    {
        NavigateTo<T>(parameter);
    }

    /// <summary>
    /// Destroys the cached screen of <typeparamref name="T"/> and releases its scope.
    /// </summary>
    /// <returns><c>true</c> when the screen was cached.</returns>
    bool RemoveCached<T>() where T : IViewModel => false;

    /// <summary>
    /// Destroys every cached screen of this stack and releases their scopes.
    /// </summary>
    void ClearCache()
    {
    }

    /// <summary>
    /// Screens held by the cache of this stack.
    /// </summary>
    IReadOnlyList<object> Cached => [];

    /// <summary>
    /// Destroys every screen of the stack and completes when the thread that owns them has done it, so an
    /// application can await the release at exit. A stack that keeps no screens completes immediately.
    /// </summary>
    /// <param name="cancellationToken">Stops waiting for the UI thread; the shutdown itself is not undone.</param>
    /// <returns>A task that completes when the screens are paused and destroyed.</returns>
    Task ShutdownAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
