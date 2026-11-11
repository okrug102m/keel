using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class FragmentKeyTests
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
    public void CreateFragment_StoresTheFragmentAndNotifiesIt()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = service.CreateFragment<TestFragment>("main");

        Assert.Same(fragment, service.Find("main"));
        Assert.Same(fragment, service.Require<TestFragment>("main"));
        Assert.Equal(1, fragment.Created);
        Assert.Equal(["main"], service.Keys);
    }

    [Fact]
    public void CreateFragment_WithTheSameKey_ReplacesAndDestroysThePrevious()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var first = service.CreateFragment<TestFragment>("main");
        var second = service.CreateFragment<OtherTestFragment>("main");

        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Created);
        Assert.Same(second, service.Find("main"));
        Assert.Equal(["main"], service.Keys);
    }

    [Fact]
    public void CreateFragment_WithTwoKeys_KeepsTwoInstancesOfOneType()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var left = service.CreateFragment<TestFragment>("Left");
        var right = service.CreateFragment<TestFragment>("Right");

        Assert.NotSame(left, right);
        Assert.Same(left, service.Find("Left"));
        Assert.Same(right, service.Find("Right"));
        Assert.Equal(["Left", "Right"], service.Keys);
        Assert.Equal(2, service.Fragments.Count);
    }

    [Fact]
    public void CreateFragment_PassesArgumentsToTheConstructor()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        var fragment = service.CreateFragment<ParameterizedFragment>("chart", 42, "sales");

        Assert.Equal(42, fragment.Value);
        Assert.Equal("sales", fragment.Title);
    }

    [Fact]
    public void SetFragment_WithAnInstanceOwnedByType_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var fragment = service.GetOrCreate<TestFragment>();

        var exception = Assert.Throws<InvalidOperationException>(() => service.SetFragment("main", fragment));

        Assert.Contains("one place only", exception.Message);
        Assert.Null(service.Find("main"));
    }

    [Fact]
    public void SetFragment_WithAnInstanceOwnedByAnotherKey_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var fragment = service.CreateFragment<TestFragment>("main");

        Assert.Throws<InvalidOperationException>(() => service.SetFragment("other", fragment));
    }

    [Fact]
    public void SetFragment_WithNull_EmptiesTheKey()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var fragment = service.CreateFragment<TestFragment>("main");

        service.SetFragment("main", null);

        Assert.Null(service.Find("main"));
        Assert.Equal(1, fragment.Destroyed);
        Assert.Empty(service.Keys);
    }

    [Fact]
    public void Find_WithAnUnknownKey_ReturnsNull()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.Null(service.Find("unknown"));
    }

    [Fact]
    public void Find_WithAnEmptyKey_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();

        Assert.Throws<ArgumentException>(() => service.Find("  "));
    }

    [Fact]
    public void Require_WithAnotherType_Throws()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        service.CreateFragment<TestFragment>("main");

        Assert.Throws<KeyNotFoundException>(() => service.Require<OtherTestFragment>("main"));
        Assert.False(service.TryGet<OtherTestFragment>("main", out _));
    }

    [Fact]
    public void KeyChanged_IsRaisedOnCreateReplaceAndRemove()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var changes = new List<(string Key, IFragment? Fragment)>();
        service.KeyChanged += (_, args) => changes.Add((args.Key, args.Fragment));

        var first = service.CreateFragment<TestFragment>("main");
        var second = service.CreateFragment<TestFragment>("main");
        service.RemoveFragment("main");

        Assert.Equal(3, changes.Count);
        Assert.Equal(("main", (IFragment?)first), changes[0]);
        Assert.Equal(("main", (IFragment?)second), changes[1]);
        Assert.Equal(("main", (IFragment?)null), changes[2]);
    }

    [Fact]
    public void KeyChanged_ForAnotherKey_IsIgnoredByTheSlot()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var raised = 0;
        service.KeyChanged += (_, _) => raised++;

        service.CreateFragment<TestFragment>("main");

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Dispose_DestroysEveryFragmentOnce_WhenBothStoresAreUsed()
    {
        using var container = BuildContainer();
        var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var typed = service.GetOrCreate<TestFragment>();
        var keyed = service.CreateFragment<OtherTestFragment>("main");

        service.Dispose();

        Assert.Equal(1, typed.Destroyed);
        Assert.Equal(1, keyed.Destroyed);
        Assert.Empty(service.Fragments);
        Assert.Empty(service.Keys);
        scope.Dispose();
    }

    [Fact]
    public void RemoveFragment_DestroysTheFragment_AndTheNextCreateStartsFresh()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IFragmentService>();
        var first = service.CreateFragment<TestFragment>("main");

        Assert.True(service.RemoveFragment("main"));
        Assert.False(service.RemoveFragment("main"));

        var second = service.CreateFragment<TestFragment>("main");

        Assert.NotSame(first, second);
        Assert.Equal(1, first.Destroyed);
        Assert.Equal(1, second.Created);
    }
}

public sealed class ParameterizedFragment : Fragment
{
    public ParameterizedFragment(int value, string title)
    {
        Value = value;
        Title = title;
    }

    public int Value { get; }

    public string Title { get; }
}
