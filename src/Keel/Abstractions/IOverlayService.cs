using Keel.Models;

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
    /// Applies new parameters to an open overlay without recreating its view, which is how a full-screen
    /// layer becomes a corner picture-in-picture and back again.
    /// </summary>
    /// <param name="viewModel">View model the overlay was opened with.</param>
    /// <param name="options">New placement, size and dismissal flags.</param>
    /// <returns><c>true</c> when the overlay was open and the parameters were applied.</returns>
    /// <remarks>
    /// The container, its <c>DataContext</c> and the state of the view stay as they are; only layout and the
    /// dismissal flags change. Implementations that do not support this report <c>false</c>.
    /// </remarks>
    bool Update(object viewModel, OverlayOptions options) => false;

    /// <summary>
    /// Closes the overlay on top of the stack, which is what the system back button asks for on Android.
    /// </summary>
    /// <remarks>Implementations that do not support this do nothing.</remarks>
    void CloseTop()
    {
    }

    /// <summary>
    /// True while at least one overlay is open.
    /// </summary>
    bool IsOpen { get; }

    /// <summary>
    /// Hands the service the host it draws into: the platform host calls it as soon as it joins the visual
    /// tree, so an application with its own container only calls it itself. An implementation that draws
    /// nowhere ignores the argument, and the core never inspects it.
    /// </summary>
    /// <param name="host">Platform host object, usually the <c>OverlayHost</c> control.</param>
    void AttachHost(object? host)
    {
    }

    /// <summary>
    /// Takes the host back when it leaves the visual tree, so a host that is gone never receives the next
    /// overlay. The service returns to the host that was attached before it.
    /// </summary>
    /// <param name="host">Host that was passed to <see cref="AttachHost"/>.</param>
    void DetachHost(object? host)
    {
    }
}
