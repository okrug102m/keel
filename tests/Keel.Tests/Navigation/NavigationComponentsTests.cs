using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The parts the navigation stack is built from: the history, the cache and the release order. Each one is
/// checked on its own, without a navigation operation in the way.
/// </summary>
public class NavigationComponentsTests
{
    [Fact]
    public void Stack_KeepsTheScreensInOrder_AndReportsTheCurrentOne()
    {
        using var provider = BuildContainer();
        var gate = new Lock();
        var stack = new NavigationStack(gate);
        var first = CreateElement<TestScreen>(provider, cached: false);
        var second = CreateElement<OtherScreen>(provider, cached: false);

        Assert.Null(stack.Current);
        Assert.Equal(0, stack.Count);
        Assert.False(stack.CanGoBack);

        stack.Push(first);

        Assert.Same(first, stack.Current);
        Assert.False(stack.CanGoBack);

        stack.Push(second);

        Assert.Same(second, stack.Current);
        Assert.Equal(2, stack.Count);
        Assert.True(stack.CanGoBack);

        Assert.Same(second, stack.Pop());
        Assert.Same(first, stack.Current);
        Assert.Same(first, stack.Pop());
        Assert.Null(stack.Pop());
        Assert.Null(stack.Pop());
    }

    [Fact]
    public void Stack_TryPop_OnlyTakesTheCurrentScreen()
    {
        using var provider = BuildContainer();
        var stack = new NavigationStack(new Lock());
        var first = CreateElement<TestScreen>(provider, cached: false);
        var second = CreateElement<OtherScreen>(provider, cached: false);
        stack.Push(first);
        stack.Push(second);

        Assert.False(stack.TryPop(first));
        Assert.Equal(2, stack.Count);

        Assert.True(stack.TryPop(second));
        Assert.Same(first, stack.Current);
    }

    [Fact]
    public void Stack_Snapshot_IsACopy_AndRemoveWorksInAnyPosition()
    {
        using var provider = BuildContainer();
        var stack = new NavigationStack(new Lock());
        var first = CreateElement<TestScreen>(provider, cached: false);
        var second = CreateElement<OtherScreen>(provider, cached: false);
        stack.Push(first);
        stack.Push(second);

        var snapshot = stack.Snapshot();
        snapshot.Clear();

        Assert.Equal(2, stack.Count);
        Assert.Equal(1, stack.IndexOf(second));

        Assert.True(stack.Remove(first));
        Assert.False(stack.Remove(first));
        Assert.Same(second, stack.Current);
    }

    [Fact]
    public void Cache_KeepsOneScreenPerType_AndForgetsWithoutDestroying()
    {
        using var provider = BuildContainer();
        var cache = new NavigationCache(new Lock());
        var chats = CreateElement<TestScreen>(provider, cached: true);
        var contacts = CreateElement<OtherScreen>(provider, cached: true);

        cache.Add(typeof(TestScreen), chats);
        cache.Add(typeof(OtherScreen), contacts);

        Assert.Same(chats, cache.Find(typeof(TestScreen)));
        Assert.Equal(2, cache.Count);
        Assert.Equal([chats, contacts], cache.Snapshot());

        Assert.Same(chats, cache.Remove(typeof(TestScreen)));
        Assert.Null(cache.Find(typeof(TestScreen)));
        Assert.Null(cache.Remove(typeof(TestScreen)));
        Assert.Equal(0, ((TestScreen)chats.ViewModel).Destroyed);

        var detached = cache.DetachAll();

        Assert.Equal([contacts], detached);
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void Cache_RejectsASecondScreenOfTheSameType()
    {
        using var provider = BuildContainer();
        var cache = new NavigationCache(new Lock());
        var first = CreateElement<TestScreen>(provider, cached: true);
        var second = CreateElement<TestScreen>(provider, cached: true);
        cache.Add(typeof(TestScreen), first);

        Assert.Throws<ArgumentException>(() => cache.Add(typeof(TestScreen), second));
    }

    [Fact]
    public void DetachAll_ReturnsTheHistoryFirst_ThenTheCacheOnlyScreens_WithoutDuplicates()
    {
        using var provider = BuildContainer();
        var gate = new Lock();
        var stack = new NavigationStack(gate);
        var cache = new NavigationCache(gate);
        var release = new NavigationRelease(stack, cache, gate, detachOwner: null);
        var first = CreateElement<TestScreen>(provider, cached: false);
        var second = CreateElement<OtherScreen>(provider, cached: false);
        var cached = CreateElement<CachedOnlyScreen>(provider, cached: true);

        // The cached screen is in both collections: it must be released once.
        stack.Push(first);
        stack.Push(second);
        stack.Push(cached);
        cache.Add(typeof(TestScreen), first);
        cache.Add(typeof(CachedOnlyScreen), cached);

        var elements = release.DetachAll();

        Assert.Equal([first, second, cached], elements);
        Assert.Equal(0, stack.Count);
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void ReleaseAll_DetachesTheOwnerFirst_AndReleasesTheScreensOnce()
    {
        var entries = new List<string>();
        using var provider = BuildContainer(entries);
        var gate = new Lock();
        var stack = new NavigationStack(gate);
        var cache = new NavigationCache(gate);
        var release = new NavigationRelease(stack, cache, gate, () => entries.Add("owner"));
        var first = CreateElement<OrderFirstScreen>(provider, cached: false);
        var second = CreateElement<OrderSecondScreen>(provider, cached: false);
        var cached = CreateElement<CachedOrderScreen>(provider, cached: true);
        stack.Push(first);
        stack.Push(second);

        var elements = release.DetachAll();
        elements.Add(cached);

        release.ReleaseAll(elements);
        release.ReleaseAll(elements);

        Assert.Equal(["owner", "first", "second", "cached"], entries);
        Assert.True(release.Completion.IsCompleted);
    }

    [Fact]
    public void Complete_FinishesAReleaseWithoutScreens()
    {
        var gate = new Lock();
        var release = new NavigationRelease(
          new NavigationStack(gate),
          new NavigationCache(gate),
          gate,
          detachOwner: null);

        release.Complete();

        Assert.True(release.Completion.IsCompleted);
    }

    private static ServiceProvider BuildContainer(List<string>? entries = null)
    {
        var services = new ServiceCollection();
        services.AddScoped<TestScreen>();
        services.AddScoped<OtherScreen>();
        services.AddScoped<CachedOnlyScreen>();
        services.AddScoped<CachedOrderScreen>();
        services.AddScoped<OrderFirstScreen>();
        services.AddScoped<OrderSecondScreen>();

        if (entries is not null)
        {
            services.AddSingleton(entries);
        }

        return services.BuildServiceProvider();
    }

    private static NavigationElement CreateElement<T>(ServiceProvider provider, bool cached)
    {
        var scope = provider.GetRequiredService<IServiceScopeFactory>().CreateScope();

        return NavigationElement.Create(scope, typeof(T), parameter: null, cached);
    }
}

/// <summary>
/// A screen that never enters the history, so a cache-only element is easy to tell from a stacked one.
/// </summary>
public class CachedOnlyScreen : ScreenStub
{
}

public class OrderFirstScreen : ScreenStub
{
    private readonly List<string> _entries;

    public OrderFirstScreen(List<string> entries) => _entries = entries;

    public override void OnDestroy()
    {
        _entries.Add("first");
        base.OnDestroy();
    }
}

public class OrderSecondScreen : ScreenStub
{
    private readonly List<string> _entries;

    public OrderSecondScreen(List<string> entries) => _entries = entries;

    public override void OnDestroy()
    {
        _entries.Add("second");
        base.OnDestroy();
    }
}

public class CachedOrderScreen : ScreenStub
{
    private readonly List<string> _entries;

    public CachedOrderScreen(List<string> entries) => _entries = entries;

    public override void OnDestroy()
    {
        _entries.Add("cached");
        base.OnDestroy();
    }
}
