using Keel.Abstractions.Modules;
using Microsoft.Extensions.DependencyInjection;

[assembly: Keel.Attributes.KeelModule("Orders")]

namespace Keel.Tests.Runtime;

public class ModuleRegistrationTests
{
    [Fact]
    public void AddKeelModule_RegistersScreensFragmentsAndServicesOnce()
    {
        OrdersModule.Configured = 0;
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<OrdersModule>(services);
        Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<OrdersModule>(services);

        using var provider = services.BuildServiceProvider();

        Assert.Equal(1, OrdersModule.Configured);
        Assert.NotNull(provider.GetService<OrdersScreen>());
        Assert.NotNull(provider.GetService<OrdersFragment>());
        Assert.NotNull(provider.GetService<ModuleDependency>());
        Assert.True(provider.GetRequiredService<IKeelModuleTable>().TryResolve("Orders", out var moduleType));
        Assert.Equal(typeof(OrdersModule), moduleType);
    }

    [Fact]
    public void AddKeelModule_ResolvesAKeyedScreenByItsRoute()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<KeyedModule>(services);

        using var provider = services.BuildServiceProvider();
        var routes = provider.GetRequiredService<IRouteTable>();

        Assert.True(routes.TryResolve("orders-route", out var screen));
        Assert.Equal(typeof(KeyedScreen), screen);
    }

    [Fact]
    public void GeneratedModuleExtension_RegistersTheModuleAndItsTable()
    {
        OrdersModule.Configured = 0;
        var services = new ServiceCollection();

        // The generated entry point adds the module once even when the application calls it twice.
        Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule(services);
        Keel.Generated.Orders.OrdersModuleExtensions.AddOrdersModule(services);

        using var provider = services.BuildServiceProvider();

        Assert.Equal(1, OrdersModule.Configured);
        Assert.NotNull(provider.GetService<OrdersScreen>());
        Assert.True(provider.GetRequiredService<IKeelModuleTable>().TryResolve("Orders", out var moduleType));
        Assert.Equal(typeof(OrdersModule), moduleType);
    }

    [Fact]
    public void AddKeelModule_RejectsARouteDeclaredByTheApplication()
    {
        var services = new ServiceCollection();
        services.AddKeel(Keel.Generated.KeelRegistration.Instance);
        Keel.Extensions.Modules.ModuleServiceCollectionExtensions.AddKeelModule<ConflictModule>(services);

        using var provider = services.BuildServiceProvider();

        var error = Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<IRouteTable>());
        Assert.Contains("conflict-route", error.Message, StringComparison.Ordinal);
    }
}

[KeelModule("Orders")]
public sealed class OrdersModule : IKeelModule
{
    public static int Configured { get; set; }

    public void Configure(IKeelModuleBuilder builder)
    {
        Configured++;
        builder.Services.AddSingleton<ModuleDependency>();
        builder.Screen<OrdersScreen>();
        builder.Fragment<OrdersFragment>();
    }
}

[KeelModule("Keyed")]
public sealed class KeyedModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder)
    {
        builder.Screen("orders").Route("orders-route");
        builder.Fragment("orders-fragment");
    }
}

public sealed class ModuleDependency;

[View(typeof(OrdersView))]
public sealed class OrdersScreen : ViewModel;

public sealed class OrdersView;

[View(typeof(OrdersFragmentView))]
public sealed class OrdersFragment : Fragment;

public sealed class OrdersFragmentView;

[View(typeof(KeyedView), Key = "orders")]
public sealed class KeyedScreen : ViewModel;

public sealed class KeyedView;

[View(typeof(KeyedFragmentView), Key = "orders-fragment")]
public sealed class KeyedFragment : Fragment;

public sealed class KeyedFragmentView;

[KeelModule("Conflict")]
public sealed class ConflictModule : IKeelModule
{
    public void Configure(IKeelModuleBuilder builder) => builder.Screen<ConflictScreen>().Route("conflict-route");
}

[View(typeof(ConflictView))]
[Route("conflict-route")]
public sealed class ConflictScreen : ViewModel;

public sealed class ConflictView;
