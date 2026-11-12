namespace Keel.Abstractions;

/// <summary>
/// Shows a view model on top of the content of <c>OverlayHost</c> and returns its result, which is the way to
/// ask the user something where there are no separate windows at all.
/// </summary>
/// <remarks>
/// The host lives in the main window: the service finds the one registered in the container, so the markup
/// needs no name and the same view model works with a window, an overlay or a test host.
/// </remarks>
public interface IOverlayService
{
    /// <summary>
    /// Resolves <typeparamref name="TViewModel"/>, shows it as an overlay and completes with the result the
    /// view model sets; <c>null</c> when the overlay was dismissed.
    /// </summary>
    Task<TResult?> ShowAsync<TViewModel, TResult>(OverlayOptions? options = null, CancellationToken cancellationToken = default)
      where TViewModel : class;

    /// <summary>
    /// Shows an already created view model as an overlay. The caller owns its lifetime: the overlay does not
    /// create it and does not dispose it.
    /// </summary>
    Task<TResult?> ShowAsync<TViewModel, TResult>(
      TViewModel viewModel,
      OverlayOptions? options = null,
      CancellationToken cancellationToken = default)
      where TViewModel : class;

    /// <summary>
    /// Closes the overlay of <paramref name="viewModel"/>; ignored when it is not open.
    /// </summary>
    /// <param name="viewModel">View model the overlay was opened with.</param>
    /// <param name="result">Result the awaiting caller receives.</param>
    void Close(object viewModel, object? result = null);

    /// <summary>
    /// True while at least one overlay is open.
    /// </summary>
    bool IsOpen { get; }
}
