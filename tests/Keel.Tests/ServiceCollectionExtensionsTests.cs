using Keel.Abstractions;
using Keel.Extensions;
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
            first.ServiceProvider.GetRequiredService<IFragmentStore>(),
            second.ServiceProvider.GetRequiredService<IFragmentStore>());
        Assert.NotSame(
            first.ServiceProvider.GetRequiredService<IMessengerService>(),
            second.ServiceProvider.GetRequiredService<IMessengerService>());
    }

    [Fact]
    public void AddKeel_ResolvesOneFragmentServiceThroughEveryInterface()
    {
        var (services, _) = CreateServices();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.Same(service, scope.ServiceProvider.GetRequiredService<IFragmentStore>());
        Assert.Same(service, scope.ServiceProvider.GetRequiredService<ITypedFragments>());
        Assert.Same(service, scope.ServiceProvider.GetRequiredService<IFragmentSlots>());
        Assert.Same(service, service.TypeFragment);
        Assert.Same(service, service.KeyFragment);
    }

    [Fact]
    public void AddKeel_DestroysAFragmentOnce_WhenTheScopeIsDisposed()
    {
        var (services, _) = CreateServices();
        using var provider = services.BuildServiceProvider();
        var scope = provider.CreateScope();
        var fragments = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = fragments.KeyFragment.CreateFragment<TestFragment>("main");
        scope.Dispose();

        Assert.Equal(1, fragment.Destroyed);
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
