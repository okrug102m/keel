using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

public class ApplicationMessengerTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        services.AddKeel();
        services.AddScoped<Listener>();

        return services.BuildServiceProvider();
    }

    [Fact]
    public void ApplicationChannel_IsTheSameInstanceInEveryScope()
    {
        using var container = BuildContainer();
        using var first = container.CreateScope();
        using var second = container.CreateScope();

        Assert.Same(
          container.GetRequiredService<IApplicationMessenger>(),
          second.ServiceProvider.GetRequiredService<IApplicationMessenger>());

        Assert.NotSame(
          first.ServiceProvider.GetRequiredService<IMessengerService>(),
          second.ServiceProvider.GetRequiredService<IMessengerService>());
    }

    [Fact]
    public void MessagePublishedInOneScope_ReachesASubscriberOfAnother()
    {
        using var container = BuildContainer();
        using var first = container.CreateScope();
        using var second = container.CreateScope();
        var listener = second.ServiceProvider.GetRequiredService<Listener>();
        var channel = first.ServiceProvider.GetRequiredService<IApplicationMessenger>();

        using var subscription = channel.Subscribe<Signal>(listener.OnSignal);

        channel.Publish(new Signal());

        Assert.Equal(1, listener.Count);
    }

    [Fact]
    public void ScreenChannel_DoesNotLeakIntoTheApplicationOne()
    {
        using var container = BuildContainer();
        using var scope = container.CreateScope();
        var listener = scope.ServiceProvider.GetRequiredService<Listener>();
        var screen = scope.ServiceProvider.GetRequiredService<IMessengerService>();
        var application = scope.ServiceProvider.GetRequiredService<IApplicationMessenger>();

        using var subscription = screen.Subscribe<Signal>(listener.OnSignal);

        application.Publish(new Signal());

        Assert.Equal(0, listener.Count);
    }

    public sealed record Signal;

    public sealed class Listener
    {
        public int Count { get; private set; }

        public void OnSignal(Signal signal) => Count++;
    }
}
