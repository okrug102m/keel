using AvaloniaApp.Modules.Orders.Views;

namespace AvaloniaApp.Modules.Orders;

/// <summary>Screen of the demo module.</summary>
[View(typeof(ModuleOrdersView))]
[Route("module-orders")]
public partial class ModuleOrdersViewModel : ViewModel
{
    /// <summary>Creates the screen with the text of the module service.</summary>
    /// <param name="service">Service registered by the module.</param>
    public ModuleOrdersViewModel(ModuleOrdersService service)
    {
        ArgumentNullException.ThrowIfNull(service);

        Message = service.Message;
    }

    /// <summary>Text of the module service.</summary>
    public string Message { get; }
}
