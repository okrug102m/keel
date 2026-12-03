namespace Keel.Abstractions.Navigation;

/// <summary>What a screen filter sees before a screen is created.</summary>
/// <param name="viewModelType">Type of the screen about to open.</param>
/// <param name="parameter">Value passed to <c>OnNavigatedTo</c>.</param>
/// <param name="saveHistory">Whether the current screen stays on the stack, paused.</param>
/// <param name="route">Route used to open the screen, or <c>null</c> for typed navigation.</param>
/// <param name="services">Container of the application.</param>
public sealed class ScreenContext(
  Type viewModelType,
  object? parameter,
  bool saveHistory,
  string? route,
  IServiceProvider services)
{
    /// <summary>Type of the screen about to open.</summary>
    public Type ViewModelType { get; } = viewModelType;

    /// <summary>Value passed to <c>OnNavigatedTo</c>.</summary>
    public object? Parameter { get; } = parameter;

    /// <summary>Whether the current screen stays on the stack, paused.</summary>
    public bool SaveHistory { get; } = saveHistory;

    /// <summary>Route used to open the screen, or <c>null</c> for typed navigation.</summary>
    public string? Route { get; } = route;

    /// <summary>Container of the application.</summary>
    public IServiceProvider Services { get; } = services;
}

/// <summary>Continues the filter chain and opens the screen when it is reached.</summary>
public delegate Task ScreenNext();

/// <summary>
/// A navigation filter, modelled after the endpoint filters of Minimal API. It runs on the UI thread before
/// the screen is created; not calling <see cref="ScreenNext"/> keeps the current screen and the stack intact.
/// </summary>
public interface IScreenFilter
{
    /// <summary>Runs the filter.</summary>
    /// <param name="context">The screen about to open.</param>
    /// <param name="continuation">The rest of the chain.</param>
    Task InvokeAsync(ScreenContext context, ScreenNext continuation);
}
