using Microsoft.Extensions.DependencyInjection;

[assembly: Keel.Attributes.KeelModule("Orders")]

namespace AvaloniaApp.Modules.Orders;

/// <summary>
/// Demo module: one screen, one keyed fragment and one service. The application adds it with one call and
/// does not name any of the types in this file.
/// </summary>
[Keel.Attributes.KeelModule("Orders")]
public sealed class OrdersModule : Keel.Abstractions.Modules.IKeelModule
{
    /// <inheritdoc />
    public void Configure(Keel.Abstractions.Modules.IKeelModuleBuilder builder)
    {
        builder.Services.AddSingleton<ModuleOrdersService>();
        builder.Services.AddSingleton<IShellSection, OrdersSection>();
        builder.Screen<ModuleOrdersViewModel>().Fragment("module-badge");
    }
}
