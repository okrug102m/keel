using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class FragmentServiceTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<IFragmentService, FragmentService>();
        services.AddTransient<TestFragment>();
        services.AddTransient<OtherTestFragment>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void GetOrCreate_ResolvesOnce_AndCachesByType()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = service.GetOrCreate<TestFragment>();

        Assert.Same(fragment, service.GetOrCreate<TestFragment>());
        Assert.Same(fragment, service.Require<TestFragment>());
        Assert.Equal(1, fragment.Created);
        Assert.Single(service.Fragments);
    }

    [Fact]
    public void GetOrCreate_GivesTheFragmentItsScope()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = service.GetOrCreate<TestFragment>();

        Assert.Same(scope.ServiceProvider, fragment.Services);
        Assert.NotNull(fragment.Services.GetService<IFragmentService>());
    }

    [Fact]
    public void GetOrCreate_WithAnotherType_KeepsBothFragments()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var first = service.GetOrCreate<TestFragment>();
        var second = service.GetOrCreate<OtherTestFragment>();

        Assert.NotSame(first, second);
        Assert.Equal(2, service.Fragments.Count);
    }

    [Fact]
    public void GetOrCreate_WithNonFragmentType_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.Throws<ArgumentException>(() => service.GetOrCreate(typeof(string)));
    }

    [Fact]
    public void GetOrCreate_WithUnregisteredType_BuildsItWithoutRegistration()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = service.GetOrCreate<UnregisteredFragment>();

        Assert.IsType<UnregisteredFragment>(fragment);
        Assert.Same(scope.ServiceProvider, fragment.Services);
    }

    [Fact]
    public void Require_WhenFragmentWasNotCreated_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.Throws<KeyNotFoundException>(() => service.Require<TestFragment>());
    }

    [Fact]
    public void TryGet_WhenFragmentWasNotCreated_ReturnsFalse()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.False(service.TryGet<TestFragment>(out var fragment));
        Assert.Null(fragment);
    }

    [Fact]
    public void TryGet_WhenFragmentIsCached_ReturnsIt()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var created = service.GetOrCreate<TestFragment>();

        Assert.True(service.TryGet<TestFragment>(out var fragment));
        Assert.Same(created, fragment);
    }

    [Fact]
    public void Remove_DestroysTheFragment_AndTheNextAccessCreatesANewOne()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var fragment = service.GetOrCreate<TestFragment>();

        Assert.True(service.Remove<TestFragment>());

        Assert.Empty(service.Fragments);
        Assert.Equal(1, fragment.Destroyed);

        var restored = service.GetOrCreate<TestFragment>();
        Assert.NotSame(fragment, restored);
        Assert.Equal(1, restored.Created);
    }

    [Fact]
    public void Remove_WithUnknownType_ReturnsFalse()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.False(service.Remove<TestFragment>());
    }

    [Fact]
    public void Dispose_DestroysCachedFragments_OnlyOnce()
    {
        using var container = BuildContainer();
        var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var first = service.GetOrCreate<TestFragment>();
        var second = service.GetOrCreate<OtherTestFragment>();

        service.Dispose();
        service.Dispose();

        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Destroyed);
        Assert.Empty(service.Fragments);
        scope.Dispose();
    }

    [Fact]
    public void ScopeDisposal_DoesNotThrowAfterFragmentWasRemoved()
    {
        using var container = BuildContainer();
        var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        service.GetOrCreate<TestFragment>();
        service.Remove<TestFragment>();

        var exception = Record.Exception(scope.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void GetOrCreate_AfterDispose_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        service.Dispose();

        Assert.Throws<ObjectDisposedException>(() => service.GetOrCreate<TestFragment>());
    }
}

public class UnregisteredFragment : Fragment
{
}
