using Keel.Extensions;
using Keel.Notifications;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The rich notification port belongs to the package, not to the core: nothing answers it until the application
/// asks for the package, and a registration of the application wins either way.
/// </summary>
public class RichNotificationRegistrationTests
{
    [Fact]
    public void Register_AddsThePortWhenNothingAnswers()
    {
        var services = new ServiceCollection();
        var expected = new StubRichNotificationService();

        RichNotificationRegistration.Register(services, _ => expected);
        using var provider = services.BuildServiceProvider();

        Assert.Same(expected, provider.GetRequiredService<IRichNotificationService>());
    }

    [Fact]
    public void Register_LeavesARegistrationOfTheApplicationMadeBeforeTheCall()
    {
        var services = new ServiceCollection();
        var mine = new StubRichNotificationService();
        services.AddSingleton<IRichNotificationService>(mine);

        RichNotificationRegistration.Register(services, _ => new StubRichNotificationService());
        using var provider = services.BuildServiceProvider();

        Assert.Same(mine, provider.GetRequiredService<IRichNotificationService>());
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IRichNotificationService));
    }

    [Fact]
    public void Register_IsUndoneByARegistrationOfTheApplicationMadeAfterTheCall()
    {
        var services = new ServiceCollection();
        RichNotificationRegistration.Register(services, _ => new StubRichNotificationService());
        var mine = new StubRichNotificationService();
        services.AddSingleton<IRichNotificationService>(mine);

        using var provider = services.BuildServiceProvider();

        Assert.Same(mine, provider.GetRequiredService<IRichNotificationService>());
    }

    [Fact]
    public void Register_RejectsAMissingContainer()
    {
        Assert.Throws<ArgumentNullException>(
          () => RichNotificationRegistration.Register(null!, _ => new StubRichNotificationService()));
    }

    [Fact]
    public void Register_RejectsAMissingFactory()
    {
        Assert.Throws<ArgumentNullException>(
          () => RichNotificationRegistration.Register(new ServiceCollection(), null!));
    }
}

/// <summary>
/// A rich notification service that does nothing, so the registration can be checked without an activity.
/// </summary>
internal sealed class StubRichNotificationService : IRichNotificationService
{
    public event EventHandler<RichNotificationActionEvent>? ActionInvoked
    {
        add => _ = value;
        remove => _ = value;
    }

    public event EventHandler<RichNotificationReplyEvent>? ReplyReceived
    {
        add => _ = value;
        remove => _ = value;
    }

    public Task ShowAsync(RichNotification notification, CancellationToken cancellationToken = default) =>
      Task.CompletedTask;

    public Task CancelAsync(string id, CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task CancelAllAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
