using Keel.Abstractions;

namespace Keel.Testing;

/// <summary>
/// <see cref="INavigationService"/> that records what a screen asked for instead of building a stack, so a
/// test verifies the intent without a container of screens.
/// </summary>
public sealed class NavigationRecorder : INavigationService
{
    private readonly List<Type> _navigations = [];
    private readonly List<object?> _parameters = [];
    private readonly List<object?> _results = [];

    /// <inheritdoc />
    public event Action<IViewModel>? Navigated;

    /// <summary>
    /// Types passed to <see cref="NavigateTo{T}(bool)"/> and its overloads, in order.
    /// </summary>
    public IReadOnlyList<Type> Navigations => _navigations;

    /// <summary>
    /// Parameters passed along with each navigation.
    /// </summary>
    public IReadOnlyList<object?> Parameters => _parameters;

    /// <summary>
    /// Results passed to <see cref="Back()"/> and <see cref="BackAsync"/>.
    /// </summary>
    public IReadOnlyList<object?> Results => _results;

    /// <inheritdoc />
    public bool CanGoBack => Backs > 0;

    /// <summary>
    /// Number of calls to <see cref="Back()"/>, <see cref="Back(object?)"/> and <see cref="BackAsync"/>.
    /// </summary>
    public int Backs { get; private set; }

    /// <inheritdoc />
    public void NavigateTo<T>(bool saveHistory = false) where T : IViewModel
    {
        _ = saveHistory;
        _navigations.Add(typeof(T));
    }

    /// <inheritdoc />
    public void NavigateTo<T>(object? parameter, bool saveHistory = false) where T : IViewModel
    {
        _ = saveHistory;
        _navigations.Add(typeof(T));
        _parameters.Add(parameter);
    }

    /// <inheritdoc />
    public Task NavigateToAsync<T>(
      object? parameter = null,
      bool saveHistory = false,
      CancellationToken cancellationToken = default) where T : IViewModel
    {
        NavigateTo<T>(parameter, saveHistory);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Back()
    {
        Backs++;
    }

    /// <inheritdoc />
    public void Back(object? result)
    {
        Backs++;
        _results.Add(result);
    }

    /// <inheritdoc />
    public Task BackAsync(object? result = null, CancellationToken cancellationToken = default)
    {
        Back(result);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Raises <see cref="Navigated"/> so a test can drive a shell through the recorder.
    /// </summary>
    public void RaiseNavigated(IViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        Navigated?.Invoke(viewModel);
    }
}
