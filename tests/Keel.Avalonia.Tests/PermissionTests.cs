using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The permission port of the desktop: nothing is asked before use, so the same screen that asks for a
/// permission on a phone gets an answer the desktop already allows.
/// </summary>
public class PermissionTests
{
    [Theory]
    [InlineData(Capability.Notifications)]
    [InlineData(Capability.Microphone)]
    [InlineData(Capability.Camera)]
    [InlineData(Capability.Camera | Capability.Microphone | Capability.Notifications)]
    [InlineData(Capability.None)]
    public async Task Desktop_GrantsWhatItIsAskedFor(Capability capability) =>
      Assert.Equal(PermissionResult.Granted, await new DesktopPermissionService().RequestAsync(capability));

    [Fact]
    public async Task Desktop_StopsOnACancelledRequest()
    {
        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          () => new DesktopPermissionService().RequestAsync(Capability.Camera, cancellation.Token));
    }

    [Fact]
    public void AddKeelAvalonia_ReplacesTheCoreStub()
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();
        using var provider = services.BuildServiceProvider();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(IPermissionService));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(NoopPermissionService));

        Assert.IsType<DesktopPermissionService>(provider.GetRequiredService<IPermissionService>());
    }

    [Fact]
    public void TheDesktopContainer_StillHoldsTheCapabilitySet()
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();
        using var provider = services.BuildServiceProvider();

        // A permission is not a declaration: asking for the camera does not make the desktop claim a camera action.
        ICapabilityService capabilities = provider.GetRequiredService<ICapabilityService>();

        Assert.False(capabilities.IsAvailable(Capability.Camera));
        Assert.False(capabilities.IsAvailable(Capability.Microphone));
        Assert.True(capabilities.IsAvailable(Capability.OpenLink));
    }
}
