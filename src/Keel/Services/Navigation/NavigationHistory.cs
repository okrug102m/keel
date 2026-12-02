namespace Keel.Services.Navigation;

/// <summary>
/// History operations that end with the current screen or with a refusal to leave it. The stack owns the
/// storage; this type owns the lifecycle order above it.
/// </summary>
internal sealed class NavigationHistory
{
    private readonly NavigationStack _stack;
    private readonly Action<IViewModel> _navigated;

    public NavigationHistory(NavigationStack stack, Action<IViewModel> navigated)
    {
        _stack = stack ?? throw new ArgumentNullException(nameof(stack));
        _navigated = navigated ?? throw new ArgumentNullException(nameof(navigated));
    }

    public NavigationElement? Current => _stack.Current;

    public bool CanGoBack => _stack.CanGoBack;

    public async Task<bool> CanLeaveCurrentAsync(CancellationToken cancellationToken)
    {
        return Current?.ViewModel is not INavigationGuard guard
          || await guard.CanLeaveAsync(cancellationToken).ConfigureAwait(true);
    }

    /// <summary>
    /// Drops the whole history: ordinary screens are destroyed, cached ones are only paused and leave the
    /// history, so the cache keeps their state.
    /// </summary>
    public async Task ClearAsync()
    {
        while (_stack.Pop() is { } element)
        {
            if (element.IsCached)
            {
                await element.PauseAsync().ConfigureAwait(true);
                continue;
            }

            await NavigationLifetime.ReleaseElementAsync(element).ConfigureAwait(true);
        }
    }

    public async Task RemoveTopAsync()
    {
        var element = _stack.Pop()!;

        if (element.IsCached)
        {
            await element.PauseAsync().ConfigureAwait(true);
            return;
        }

        await NavigationLifetime.ReleaseElementAsync(element).ConfigureAwait(true);
    }

    public void ResumeCurrent()
    {
        if (Current is not { } element)
        {
            return;
        }

        element.Resume();
        _navigated(element.ViewModel);
    }
}
