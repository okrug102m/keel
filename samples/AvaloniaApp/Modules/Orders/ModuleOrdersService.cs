namespace AvaloniaApp.Modules.Orders;

/// <summary>Service owned by the module; the screen receives it from the container.</summary>
public sealed class ModuleOrdersService
{
    /// <summary>Text the screen shows.</summary>
    public string Message { get; } = "The module registered this screen, fragment and service with one call.";
}
