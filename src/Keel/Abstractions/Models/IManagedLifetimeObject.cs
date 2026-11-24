namespace Keel.Abstractions.Models;

/// <summary>
/// A managed object that can additionally be paused and resumed. The asynchronous hooks have no-op defaults,
/// so a screen implements only the ones it needs.
/// </summary>
public interface IManagedLifetimeObject : IManagedObject
{
    void OnPause();

    void OnResume();

    /// <summary>
    /// Asynchronous part of <see cref="Keel.Abstractions.Models.IManagedObject.OnCreated"/>; awaited by
    /// <see cref="Keel.Abstractions.Services.INavigationService.NavigateToAsync{T}"/> after the screen is shown.
    /// </summary>
    Task OnCreatedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Asynchronous part of <see cref="OnPause"/>.
    /// </summary>
    Task OnPauseAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <summary>
    /// Asynchronous part of <see cref="Keel.Abstractions.Models.IManagedObject.OnDestroy"/>; the lifetime token is still alive
    /// here and is cancelled after this method returns.
    /// </summary>
    Task OnDestroyAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
