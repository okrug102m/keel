using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The notification port: the core has no platform, so its implementation reports that it cannot show anything
/// and keeps every call harmless.
/// </summary>
public class NotificationTests
{
    [Fact]
    public void AddKeel_RegistersTheNoopService()
    {
        var services = new ServiceCollection();
        services.AddKeel(typeof(NotificationTests).Assembly);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopNotificationService>(provider.GetRequiredService<INotificationService>());
        Assert.False(provider.GetRequiredService<INotificationService>().IsSupported);
    }

    [Fact]
    public void Noop_ReportsThatThePlatformHasNoNotifications()
    {
        Assert.False(new NoopNotificationService().IsSupported);
    }

    [Fact]
    public async Task Noop_ShowsNothingAndDoesNotThrow()
    {
        var service = new NoopNotificationService();
        var message = new NotificationMessage("id", "Title", Body: "Body", Payload: "route");

        Assert.False(await service.RequestPermissionAsync(CancellationToken.None));
        await service.ShowAsync(message, CancellationToken.None);
        await service.CancelAsync(message.Id, CancellationToken.None);
        await service.CancelAllAsync(CancellationToken.None);

        Assert.Null(service.TakeActivation());
    }

    [Fact]
    public void Noop_IgnoresSubscribeAndUnsubscribe()
    {
        var service = new NoopNotificationService();
        var raised = 0;
        void onActivated(object? sender, NotificationActivation activation) => raised++;

        service.Activated += onActivated;
        service.Activated -= onActivated;

        Assert.Equal(0, raised);
        Assert.Null(service.TakeActivation());
    }
}
