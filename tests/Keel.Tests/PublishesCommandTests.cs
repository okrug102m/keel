using Keel.Abstractions;
using Keel.Attributes;
using Keel.Services;
using Keel.Testing;
using Keel.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

// A failed asynchronous command goes to KeelRuntime.UnhandledError, and the tests change that
// setting in a collection: without one they would run in parallel and interfere with each other.
[Collection(KeelRuntimeSharedState.Name)]
public class PublishesCommandTests
{
    private static ServiceProvider BuildContainer()
    {
        return TestServices.Build(services => services.AddScoped<PublishingScreen>());
    }

    private static (PublishingScreen Screen, IDisposable Subscription, Counter Counter) Open(ServiceProvider container)
    {
        var navigation = new NavigationService(container.GetRequiredService<IServiceScopeFactory>());
        IViewModel? opened = null;
        navigation.Navigated += visited => opened = visited;
        navigation.NavigateTo<PublishingScreen>();

        var screen = (PublishingScreen)opened!;
        var counter = new Counter();
        var subscription = screen.Services.GetRequiredService<IMessengerService>().Subscribe<Saved>(counter.OnSaved);

        return (screen, subscription, counter);
    }

    [Fact]
    public void SuccessfulCommand_SendsTheMessage()
    {
        using var container = BuildContainer();
        var (screen, subscription, counter) = Open(container);

        using (subscription)
        {
            screen.SaveCommand.Execute(null);
        }

        Assert.Equal(1, counter.Value);
    }

    [Fact]
    public void FailedCommand_DoesNotSendTheMessage()
    {
        using var container = BuildContainer();
        var (screen, subscription, counter) = Open(container);

        using (subscription)
        {
            screen.Failing = true;

            Assert.Throws<InvalidOperationException>(() => screen.SaveCommand.Execute(null));
        }

        Assert.Equal(0, counter.Value);
    }

    [Fact]
    public async Task SuccessfulAsyncCommand_SendsTheMessageAfterTheAwait()
    {
        using var container = BuildContainer();
        var (screen, subscription, counter) = Open(container);

        using (subscription)
        {
            await screen.ReloadCommand.ExecuteAsync(null);
        }

        Assert.Equal(1, counter.Value);
    }

    [Fact]
    public async Task FailedAsyncCommand_DoesNotSendTheMessage()
    {
        using var container = BuildContainer();
        var (screen, subscription, counter) = Open(container);

        using (subscription)
        {
            screen.Failing = true;
            await screen.ReloadCommand.ExecuteAsync(null);
        }

        Assert.Equal(0, counter.Value);
    }

    private sealed class Counter
    {
        public int Value { get; private set; }

        public void OnSaved(Saved message)
        {
            _ = message;
            Value++;
        }
    }
}

public sealed record Saved;

public sealed partial class PublishingScreen : ViewModel
{
    public bool Failing { get; set; }

    [Command]
    [Publishes(typeof(Saved))]
    private void Save()
    {
        if (Failing)
        {
            throw new InvalidOperationException("boom");
        }
    }

    [Command]
    [Publishes(typeof(Saved))]
    private async Task ReloadAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        _ = cancellationToken;

        if (Failing)
        {
            throw new InvalidOperationException("boom");
        }
    }
}
