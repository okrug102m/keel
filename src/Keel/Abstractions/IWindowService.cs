namespace Keel.Abstractions;

/// <summary>
/// Shows a window for a view model, modal or not, and completes when the window closes. The view model is
/// resolved from its own scope, so scoped services live exactly as long as the window.
/// </summary>
public interface IWindowService
{
    /// <summary>
    /// Resolves <typeparamref name="TViewModel"/>, shows it in a window and returns a task that completes when
    /// the window closes.
    /// </summary>
    /// <param name="modal">When true the window blocks the owner until it closes.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    Task ShowAsync<TViewModel>(bool modal = false, CancellationToken cancellationToken = default)
      where TViewModel : class;
}
