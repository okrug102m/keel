using System;
using Autofac;
using FragmentManager.Abstractions;
using FragmentManager.Services;

namespace FragmentManager.Tests;

public class FragmentServiceTests
{
    private static IContainer BuildContainer()
    {
        var builder = new ContainerBuilder();
        builder.RegisterType<FragmentService>().As<IFragmentService>();
        builder.RegisterType<TestFragment>();
        builder.RegisterType<OtherTestFragment>();
        return builder.Build();
    }

    [Fact]
    public void CreateFragment_AddsFragmentToCache_AndNotifiesIt()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();

        var fragment = service.CreateFragment<TestFragment>("main");

        Assert.Same(fragment, service.Fragments["main"]);
        Assert.Equal(1, fragment.Created);
        Assert.Single(service.Fragments);
    }

    [Fact]
    public void CreateFragment_WithExistingKey_DestroysPreviousFragment()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();

        var first = service.CreateFragment<TestFragment>("main");
        var second = service.CreateFragment<OtherTestFragment>("main");

        Assert.NotSame(first, second);
        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Created);
        Assert.Single(service.Fragments);
        Assert.Same(second, service.Fragments["main"]);
    }

    [Fact]
    public void SetFragment_WithSameInstance_DoesNotDestroyIt()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        var fragment = service.CreateFragment<TestFragment>("main");

        service.SetFragment("main", fragment);

        Assert.Equal(0, fragment.Destroyed);
        Assert.Equal(1, fragment.Created);
    }

    [Fact]
    public void RemoveFragment_RemovesKey_AndDestroysFragment()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        var fragment = service.CreateFragment<TestFragment>("main");

        service.RemoveFragment("main");

        Assert.False(service.Fragments.ContainsKey("main"));
        Assert.Empty(service.Fragments);
        Assert.Equal(1, fragment.Destroyed);
    }

    [Fact]
    public void RemoveFragment_WithUnknownKey_DoesNothing()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();

        var exception = Record.Exception(() => service.RemoveFragment("unknown"));

        Assert.Null(exception);
        Assert.Empty(service.Fragments);
    }

    [Fact]
    public void Dispose_AfterRemoveFragment_DoesNotThrow()
    {
        using var container = BuildContainer();
        var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        service.CreateFragment<TestFragment>("main");
        service.RemoveFragment("main");

        var exception = Record.Exception(service.Dispose);

        Assert.Null(exception);
        Assert.Empty(service.Fragments);
        scope.Dispose();
    }

    [Fact]
    public void Dispose_DestroysCachedFragments_OnlyOnce()
    {
        using var container = BuildContainer();
        var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        var first = service.CreateFragment<TestFragment>("first");
        var second = service.CreateFragment<TestFragment>("second");

        service.Dispose();
        service.Dispose();

        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Destroyed);
        scope.Dispose();
    }

    [Fact]
    public void ScopeDisposal_DoesNotThrowAfterFragmentWasRemoved()
    {
        using var container = BuildContainer();
        var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        service.CreateFragment<TestFragment>("main");
        service.RemoveFragment("main");

        var exception = Record.Exception(scope.Dispose);

        Assert.Null(exception);
    }

    [Fact]
    public void CreateFragment_AfterDispose_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();
        service.Dispose();

        Assert.Throws<ObjectDisposedException>(() => service.CreateFragment<TestFragment>("main"));
    }

    [Fact]
    public void CreateFragment_WithNonFragmentType_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.BeginLifetimeScope();
        var service = scope.Resolve<IFragmentService>();

        Assert.Throws<ArgumentException>(() => service.CreateFragment("main", typeof(string)));
    }
}
