namespace Keel.Abstractions;

/// <summary>
/// A managed object that can additionally be paused and resumed. The asynchronous hooks have no-op defaults,
/// so a screen implements only the ones it needs.
/// </summary>
public interface IManagedLifeTimeObject : IInternalManagedObject
{
    void OnPause();

    void OnResume();

    /// <summary>
    /// Asynchronous part of <see cref="IInternalManagedObject.OnCreated"/>; awaited by
    /// <see cref="INavigationService.NavigateToAsync{T}"/> after the screen is shown.
    /// </summary>
    Task OnCreatedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Asynchronous part of <see cref="OnPause"/>.
    /// </summary>
    Task OnPauseAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Asynchronous part of <see cref="IInternalManagedObject.OnDestroy"/>; the lifetime token is still alive
    /// here and is cancelled after this method returns.
    /// </summary>
    Task OnDestroyAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
