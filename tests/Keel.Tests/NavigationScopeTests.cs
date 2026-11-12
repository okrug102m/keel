using Keel.Abstractions;
using Keel.Services;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// Nested stacks and cached screens: their own history, their own cache and the lifecycle link to the screen
/// that owns them.
/// </summary>
public class NavigationScopeTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddScoped<ChatsScreen>();
        services.AddScoped<ContactsScreen>();
        services.AddScoped<DetailScreen>();
        services.AddScoped<ShellScreen>();
        services.AddSingleton<SharedScreen>();
        services.AddScoped<TestFragment>();
        services.AddScoped<FragmentService>();
        services.AddScoped<IFragmentService>(provider => provider.GetRequiredService<FragmentService>());

        return services.BuildServiceProvider();
    }

    private static NavigationService CreateNavigation(ServiceProvider container)
    {
        return new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
    }

    [Fact]
    public void NestedStack_HasItsOwnHistory()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        root.NavigateTo<ShellScreen>();

        var workspace = root.CreateScope();
        workspace.NavigateTo<ChatsScreen>();

        Assert.IsType<ShellScreen>(root.Current);
        Assert.IsType<ChatsScreen>(workspace.Current);
        Assert.False(root.CanGoBack);
        Assert.False(workspace.CanGoBack);

        workspace.NavigateTo<DetailScreen>(saveHistory: true);

        Assert.IsType<ShellScreen>(root.Current);
        Assert.IsType<DetailScreen>(workspace.Current);
    }

    [Fact]
    public void NestedStack_DoesNotChangeTheRootOne()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        root.NavigateTo<ShellScreen>();
        var workspace = root.CreateScope();

        workspace.NavigateTo<ChatsScreen>();
        root.NavigateTo<DetailScreen>(saveHistory: true);

        Assert.IsType<DetailScreen>(root.Current);
        Assert.IsType<ChatsScreen>(workspace.Current);
    }

    [Fact]
    public void NavigateToCached_CreatesTheScreenOnce()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();

        workspace.NavigateToCached<ChatsScreen>("first");
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        workspace.NavigateToCached<ContactsScreen>();
        workspace.NavigateToCached<ChatsScreen>("ignored");

        Assert.Same(chats, workspace.Current);
        Assert.Equal(1, chats.Created);
        Assert.Equal(1, chats.Paused);
        Assert.Equal(1, chats.Resumed);
        Assert.Equal("first", chats.Parameter);
        Assert.Equal(2, workspace.Cached.Count);
    }

    [Fact]
    public void CachedScreen_KeepsItsStateAcrossASwitch()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        chats.Value = 7;

        workspace.NavigateToCached<ContactsScreen>();
        workspace.NavigateToCached<ChatsScreen>();

        Assert.Same(chats, workspace.Current);
        Assert.Equal(7, chats.Value);
        Assert.Equal(0, chats.Destroyed);
    }

    [Fact]
    public void Back_FromANormalScreen_ResumesTheCachedOne()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);

        workspace.NavigateTo<DetailScreen>(saveHistory: true);

        Assert.True(workspace.CanGoBack);

        workspace.Back();

        Assert.Same(chats, workspace.Current);
        Assert.Equal(1, chats.Resumed);
        Assert.Equal(0, chats.Destroyed);
    }

    [Fact]
    public void RemoveCached_DestroysTheScreen()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        workspace.NavigateToCached<ContactsScreen>();

        Assert.True(workspace.RemoveCached<ChatsScreen>());

        Assert.Equal(1, chats.Destroyed);
        Assert.Single(workspace.Cached);
        Assert.False(workspace.RemoveCached<ChatsScreen>());
    }

    [Fact]
    public void ClearCache_DestroysEverythingAndShowsNothing()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        workspace.NavigateToCached<ContactsScreen>();
        var contacts = Assert.IsType<ContactsScreen>(workspace.Current);
        var visited = new List<IViewModel>();
        workspace.Navigated += visited.Add;

        workspace.ClearCache();

        Assert.Equal(1, chats.Destroyed);
        Assert.Equal(1, contacts.Destroyed);
        Assert.Empty(workspace.Cached);
        Assert.Null(workspace.Current);
        Assert.Empty(visited);
    }

    [Fact]
    public void RemoveCachedCurrent_ShowsThePreviousCachedScreen()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        workspace.NavigateToCached<ContactsScreen>();
        var contacts = Assert.IsType<ContactsScreen>(workspace.Current);
        var visited = new List<IViewModel>();
        workspace.Navigated += visited.Add;

        Assert.True(workspace.RemoveCached<ContactsScreen>());

        Assert.Equal(1, contacts.Destroyed);
        Assert.Equal(0, chats.Destroyed);
        Assert.Same(chats, workspace.Current);
        Assert.Equal(1, chats.Resumed);
        Assert.Same(chats, Assert.Single(visited));
    }

    [Fact]
    public void ClearCache_WithACurrentCachedScreen_ShowsTheScreenBelow()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateTo<DetailScreen>();
        var detail = Assert.IsType<DetailScreen>(workspace.Current);
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);

        workspace.ClearCache();

        Assert.Equal(1, chats.Destroyed);
        Assert.Same(detail, workspace.Current);
        Assert.Equal(1, detail.Resumed);
        Assert.False(workspace.CanGoBack);
    }

    [Fact]
    public void Back_AfterTheCurrentCachedScreenWasRemoved_ThrowsWhenNothingIsLeft()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateTo<DetailScreen>();
        workspace.NavigateToCached<ChatsScreen>();

        Assert.True(workspace.RemoveCached<ChatsScreen>());

        Assert.False(workspace.CanGoBack);
        Assert.Throws<InvalidOperationException>(workspace.Back);
        Assert.IsType<DetailScreen>(workspace.Current);
    }

    [Fact]
    public void Back_AfterTheCurrentCachedScreenWasRemoved_ReturnsToTheStackBelow()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateTo<DetailScreen>();
        var detail = Assert.IsType<DetailScreen>(workspace.Current);
        workspace.NavigateTo<ContactsScreen>(saveHistory: true);
        var contacts = Assert.IsType<ContactsScreen>(workspace.Current);
        workspace.NavigateToCached<ChatsScreen>();

        Assert.True(workspace.RemoveCached<ChatsScreen>());

        Assert.Same(contacts, workspace.Current);
        Assert.True(workspace.CanGoBack);

        workspace.Back();

        Assert.Equal(1, contacts.Destroyed);
        Assert.Same(detail, workspace.Current);
        Assert.Equal(1, detail.Resumed);
    }

    [Fact]
    public void Dispose_DestroysTheStackAndTheCache()
    {
        using var container = BuildContainer();
        var workspace = CreateNavigation(container).CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        workspace.NavigateToCached<ContactsScreen>();
        var contacts = Assert.IsType<ContactsScreen>(workspace.Current);

        ((IDisposable)workspace).Dispose();

        Assert.Equal(1, chats.Destroyed);
        Assert.Equal(1, contacts.Destroyed);
        Assert.Empty(workspace.Cached);
    }

    [Fact]
    public void ParentPause_ReachesTheNestedStack()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        root.NavigateTo<ShellScreen>(saveHistory: true);
        var workspace = root.CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);

        root.NavigateTo<DetailScreen>(saveHistory: true);

        Assert.Equal(1, chats.Paused);

        root.Back();

        Assert.Equal(1, chats.Resumed);
    }

    [Fact]
    public void ParentPause_ReachesTheFragmentsOfTheNestedScreen()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        root.NavigateTo<ShellScreen>(saveHistory: true);
        var workspace = root.CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);
        var fragment = chats.Services
          .GetRequiredService<IFragmentService>()
          .KeyFragment
          .CreateFragment<TestFragment>("main");

        root.NavigateTo<DetailScreen>(saveHistory: true);

        Assert.Equal(1, fragment.Paused);
        Assert.Equal(0, fragment.Destroyed);
    }

    [Fact]
    public void ParentDestruction_DestroysTheNestedStack()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        root.NavigateTo<ShellScreen>();
        var shell = Assert.IsType<ShellScreen>(root.Current);
        var workspace = root.CreateScope();
        workspace.NavigateToCached<ChatsScreen>();
        var chats = Assert.IsType<ChatsScreen>(workspace.Current);

        root.NavigateTo<DetailScreen>();

        Assert.Equal(1, shell.Destroyed);
        Assert.Equal(1, chats.Destroyed);
        Assert.Empty(workspace.Cached);
    }

    [Fact]
    public void SameInstance_InTwoStacks_Throws()
    {
        using var container = BuildContainer();
        var root = CreateNavigation(container);
        var first = root.CreateScope();
        var second = root.CreateScope();

        first.NavigateTo<SharedScreen>();

        var exception = Assert.Throws<InvalidOperationException>(() => second.NavigateTo<SharedScreen>());

        Assert.Contains("SharedScreen", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void DefaultMembers_KeepAThirdPartyImplementationCompiling()
    {
        INavigationService navigation = new FakeNavigationService();

        Assert.Same(navigation, navigation.CreateScope());
        Assert.Null(navigation.Current);
        Assert.Empty(navigation.Cached);
        Assert.False(navigation.RemoveCached<ChatsScreen>());

        navigation.ClearCache();
        navigation.NavigateToCached<ChatsScreen>("value");

        Assert.Equal([typeof(ChatsScreen)], ((FakeNavigationService)navigation).NavigatedTo);
    }
}

/// <summary>
/// Screen with the counters the tests assert on.
/// </summary>
public class ScreenStub : ViewModel, INavigationAware
{
    public int Created { get; private set; }

    public int Paused { get; private set; }

    public int Resumed { get; private set; }

    public int Destroyed { get; private set; }

    public object? Parameter { get; private set; }

    public int Value { get; set; }

    public override void OnCreated() => Created++;

    public override void OnPause() => Paused++;

    public override void OnResume() => Resumed++;

    public override void OnDestroy() => Destroyed++;

    public void OnNavigatedTo(object? parameter) => Parameter = parameter;

    public void OnNavigatedFrom()
    {
    }

    public void OnNavigatedBack(object? result)
    {
    }
}

public class ChatsScreen : ScreenStub
{
}

public class ContactsScreen : ScreenStub
{
}

public class DetailScreen : ScreenStub
{
}

public class ShellScreen : ScreenStub
{
}

/// <summary>
/// Registered as a singleton, so two stacks would receive the same instance.
/// </summary>
public class SharedScreen : ScreenStub
{
}
