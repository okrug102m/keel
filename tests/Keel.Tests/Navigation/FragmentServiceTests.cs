using System.Collections.Specialized;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class FragmentServiceTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<FragmentService>();
        services.AddTransient<TestFragment>();
        services.AddTransient<OtherTestFragment>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public void Pause_ThenResume_ReachesEveryFragmentOnce()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        var typed = service.GetOrCreate<TestFragment>();
        var keyed = service.CreateFragment<OtherTestFragment>("main");

        service.PauseAll();
        service.PauseAll();
        service.ResumeAll();
        service.ResumeAll();

        Assert.Equal(1, typed.Paused);
        Assert.Equal(1, keyed.Paused);
        Assert.Equal(1, typed.Resumed);
        Assert.Equal(1, keyed.Resumed);
    }

    [Fact]
    public void FragmentCreatedWhilePaused_StartsPaused()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        service.PauseAll();
        var fragment = service.CreateFragment<TestFragment>("late");

        Assert.Equal(1, fragment.Paused);

        service.ResumeAll();

        Assert.Equal(1, fragment.Resumed);
    }

    [Fact]
    public void GetOrCreate_ResolvesOnce_AndCachesByType()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        var fragment = service.GetOrCreate<TestFragment>();

        Assert.Same(fragment, service.GetOrCreate<TestFragment>());
        Assert.Same(fragment, service.Require<TestFragment>());
        Assert.Equal(1, fragment.Created);
        Assert.Single(service.Instances);
    }

    [Fact]
    public void GetOrCreate_GivesTheFragmentItsScope()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        var fragment = service.GetOrCreate<TestFragment>();

        Assert.Same(scope.ServiceProvider, fragment.Services);
        Assert.NotNull(fragment.Services.GetService<FragmentService>());
    }

    [Fact]
    public void GetOrCreate_WithAnotherType_KeepsBothFragments()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        var first = service.GetOrCreate<TestFragment>();
        var second = service.GetOrCreate<OtherTestFragment>();

        Assert.NotSame(first, second);
        Assert.Equal(2, service.Instances.Count);
    }

    [Fact]
    public void GetOrCreate_WithNonFragmentType_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        Assert.Throws<ArgumentException>(() => service.GetOrCreate(typeof(string)));
    }

    [Fact]
    public void GetOrCreate_WithUnregisteredType_BuildsItWithoutRegistration()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        var fragment = service.GetOrCreate<UnregisteredFragment>();

        Assert.IsType<UnregisteredFragment>(fragment);
        Assert.Same(scope.ServiceProvider, fragment.Services);
    }

    [Fact]
    public void Require_WhenFragmentWasNotCreated_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        Assert.Throws<KeyNotFoundException>(() => service.Require<TestFragment>());
    }

    [Fact]
    public void TryGet_WhenFragmentWasNotCreated_ReturnsFalse()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        Assert.False(service.TryGet<TestFragment>(out var fragment));
        Assert.Null(fragment);
    }

    [Fact]
    public void TryGet_WhenFragmentIsCached_ReturnsIt()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        var created = service.GetOrCreate<TestFragment>();

        Assert.True(service.TryGet<TestFragment>(out var fragment));
        Assert.Same(created, fragment);
    }

    [Fact]
    public void Remove_DestroysTheFragment_AndTheNextAccessCreatesANewOne()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        var fragment = service.GetOrCreate<TestFragment>();

        Assert.True(service.Remove<TestFragment>());

        Assert.Empty(service.Instances);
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
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();

        Assert.False(service.Remove<TestFragment>());
    }

    [Fact]
    public void Dispose_DestroysCachedFragments_OnlyOnce()
    {
        using var container = BuildContainer();
        var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        var first = service.GetOrCreate<TestFragment>();
        var second = service.GetOrCreate<OtherTestFragment>();

        service.Dispose();
        service.Dispose();

        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Destroyed);
        Assert.Empty(service.Instances);
        scope.Dispose();
    }

    [Fact]
    public void ScopeDisposal_DoesNotThrowAfterFragmentWasRemoved()
    {
        using var container = BuildContainer();
        var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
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
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        service.Dispose();

        Assert.Throws<ObjectDisposedException>(() => service.GetOrCreate<TestFragment>());
    }

    [Fact]
    public void Dispose_DoesNotNotifyTheUiAboutTheKeysItRemoves()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<FragmentService>();
        service.CreateFragment<TestFragment>("main");

        var changed = 0;
        ((INotifyCollectionChanged)service.Fragments).CollectionChanged += (_, _) => changed++;

        service.Dispose();

        Assert.Equal(0, changed);
    }
}

public class UnregisteredFragment : Fragment
{
}
