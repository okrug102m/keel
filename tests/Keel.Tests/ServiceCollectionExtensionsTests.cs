using System;
using System.Collections.Generic;
using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class ServiceCollectionExtensionsTests
{
    private static (ServiceCollection Services, IReadOnlyList<Type> Types) CreateServices()
    {
        var services = new ServiceCollection();
        var types = services.AddKeel(typeof(ServiceCollectionExtensionsTests).Assembly);
        return (services, types);
    }

    [Fact]
    public void AddKeel_RegistersNavigationAsSingleton()
    {
        var (services, _) = CreateServices();
        using var provider = services.BuildServiceProvider();

        Assert.Same(
            provider.GetRequiredService<INavigationService>(),
            provider.GetRequiredService<INavigationService>());
    }

    [Fact]
    public void AddKeel_RegistersScopeServicesPerScope()
    {
        var (services, _) = CreateServices();
        using var provider = services.BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IFragmentService>(),
            second.ServiceProvider.GetRequiredService<IFragmentService>());
        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IMessengerService>(),
            second.ServiceProvider.GetRequiredService<IMessengerService>());
    }

    [Fact]
    public void AddKeel_CreatesWindowViewModelOnce_AndRunsItsLifecycle()
    {
        var (services, _) = CreateServices();
        var provider = services.BuildServiceProvider();

        var viewModel = provider.GetRequiredService<TestWindowViewModel>();

        Assert.Same(viewModel, provider.GetRequiredService<TestWindowViewModel>());
        Assert.Equal(1, viewModel.Created);
        Assert.Equal(0, viewModel.Destroyed);

        provider.Dispose();

        Assert.Equal(1, viewModel.Destroyed);
    }

    [Fact]
    public void AddKeel_ReturnsRenderableTypes()
    {
        var (_, types) = CreateServices();

        Assert.Contains(typeof(TestScreen), types);
        Assert.Contains(typeof(TestFragment), types);
        Assert.DoesNotContain(typeof(TestWindowViewModel), types);
    }
}
