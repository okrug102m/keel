using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class MessageHandlerTests
{
    private static ServiceProvider BuildContainer()
    {
        return TestServices.Build(services =>
        {
            services.AddScoped<ListeningScreen>();
            services.AddScoped<SilentScreen>();
        });
    }

    private static NavigationService Navigate(ServiceProvider container, out List<IViewModel> visited)
    {
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
        List<IViewModel> screens = [];
        navigation.Navigated += screens.Add;
        visited = screens;

        navigation.NavigateTo<ListeningScreen>();

        return navigation;
    }

    [Fact]
    public void ScreenHandler_ReceivesTheMessageOfItsOwnChannel()
    {
        using var container = BuildContainer();
        _ = Navigate(container, out var visited);
        var screen = (ListeningScreen)visited[^1];

        screen.Services.GetRequiredService<IMessengerService>().Publish(new Signal());

        Assert.Equal(1, screen.ScreenMessages);
    }

    [Fact]
    public void ApplicationHandler_ReceivesTheMessageOfTheApplicationChannel()
    {
        using var container = BuildContainer();
        _ = Navigate(container, out var visited);
        var screen = (ListeningScreen)visited[^1];

        container.GetRequiredService<IApplicationMessenger>().Publish(new GlobalMessage());

        Assert.Equal(1, screen.ApplicationMessages);
    }

    [Fact]
    public async Task AsynchronousHandler_IsAwaitedByPublishAsync()
    {
        using var container = BuildContainer();
        _ = Navigate(container, out var visited);
        var screen = (ListeningScreen)visited[^1];

        await container.GetRequiredService<IApplicationMessenger>().PublishAsync(new AsyncMessage());

        Assert.Equal(1, screen.AsyncMessages);
    }

    [Fact]
    public void DestroyedScreen_StopsListening()
    {
        using var container = BuildContainer();
        var navigation = Navigate(container, out var visited);
        var screen = (ListeningScreen)visited[^1];
        var application = container.GetRequiredService<IApplicationMessenger>();

        application.Publish(new GlobalMessage());

        navigation.NavigateTo<SilentScreen>();
        application.Publish(new GlobalMessage());

        Assert.Equal(1, screen.ApplicationMessages);
    }
}

public sealed record Signal;

public sealed record GlobalMessage;

public sealed record AsyncMessage;

public sealed partial class ListeningScreen : ViewModel
{
    public int ScreenMessages { get; private set; }

    public int ApplicationMessages { get; private set; }

    public int AsyncMessages { get; private set; }

    [MessageHandler]
    private void OnSignal(Signal message)
    {
        _ = message;
        ScreenMessages++;
    }

    [MessageHandler(Scope = MessageScope.Application)]
    private void OnGlobal(GlobalMessage message)
    {
        _ = message;
        ApplicationMessages++;
    }

    [MessageHandler(Scope = MessageScope.Application)]
    private async Task OnAsync(AsyncMessage message, CancellationToken cancellationToken)
    {
        _ = message;
        await Task.Yield();
        _ = cancellationToken;
        AsyncMessages++;
    }
}

public sealed class SilentScreen : ViewModel
{
}
