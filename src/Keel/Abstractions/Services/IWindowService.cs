
namespace Keel.Abstractions.Services;

/// <summary>
/// Shows a window for a view model, modal or not, and completes when the window closes. The view model is
/// resolved from its own scope, so scoped services live exactly as long as the window.
/// </summary>
/// <remarks>
/// Everything here is platform-neutral: the window system itself, the working area and the saved position are
/// the business of the package that implements the interface.
/// </remarks>
public interface IWindowService
{
    /// <summary>
    /// True when the platform can show separate windows. A single-view application — a phone — reports
    /// <c>false</c> and its show methods throw <see cref="NotSupportedException"/> instead of failing inside
    /// the UI framework; the same view model is shown with <c>IOverlayService</c> there.
    /// </summary>
    /// <remarks>The default keeps an existing implementation compiling and behaves as before.</remarks>
    bool IsSupported => true;

    /// <summary>
    /// Resolves <typeparamref name="TViewModel"/>, shows it in a window and returns a task that completes when
    /// the window closes.
    /// </summary>
    /// <param name="modal">When true the window blocks the owner until it closes.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    Task ShowAsync<TViewModel>(bool modal, CancellationToken cancellationToken = default)
      where TViewModel : class;

    /// <summary>
    /// Resolves <typeparamref name="TViewModel"/>, shows it in a window described by
    /// <paramref name="options"/> and returns a task that completes when the window closes.
    /// </summary>
    /// <param name="options">Title, size, placement and identity; <c>null</c> opens a plain modeless window.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    Task ShowAsync<TViewModel>(WindowOptions? options = null, CancellationToken cancellationToken = default)
      where TViewModel : class;

    /// <summary>
    /// Shows a view model that was created outside the container. A managed view model gets
    /// <c>OnCreated</c>/<c>OnDestroy</c> with the provider of the window scope, exactly like a resolved one.
    /// </summary>
    /// <param name="viewModel">The view model to show.</param>
    /// <param name="options">Title, size, placement and identity.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    Task ShowAsync(object viewModel, WindowOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Shows <paramref name="viewModel"/> and returns the result it sets, which is
    /// <see cref="Keel.Abstractions.Models.IDialogResultSource.Result"/>; <c>null</c> when the window was closed by its own button.
    /// </summary>
    /// <typeparam name="TResult">Type of the result.</typeparam>
    /// <param name="viewModel">View model of the dialog.</param>
    /// <param name="options">Title, size, placement and identity.</param>
    /// <param name="cancellationToken">Closes the window when cancelled.</param>
    Task<TResult?> ShowDialogAsync<TResult>(
      object viewModel,
      WindowOptions? options = null,
      CancellationToken cancellationToken = default);

    /// <summary>
    /// Closes the window of <paramref name="viewModel"/>, optionally passing a result to the awaiting caller.
    /// </summary>
    /// <returns><c>true</c> when the window was open.</returns>
    bool Close(object viewModel, object? result = null);

    /// <summary>
    /// View models of the windows that are open right now, in the order they were opened.
    /// </summary>
    IReadOnlyList<object> OpenWindows { get; }
}
