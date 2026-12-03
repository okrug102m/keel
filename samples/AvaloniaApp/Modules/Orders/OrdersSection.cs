namespace AvaloniaApp.Modules.Orders;

/// <summary>Rail entry the module contributes to the shell.</summary>
public sealed class OrdersSection : IShellSection
{
    /// <inheritdoc />
    public string TitleKey => "L2027";

    /// <inheritdoc />
    public string Route => "module-orders";
}
