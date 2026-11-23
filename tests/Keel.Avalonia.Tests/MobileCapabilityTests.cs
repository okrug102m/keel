using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The capability set of a head. The Android head derives <c>AndroidCapabilities</c> and the web head derives
/// <c>WebCapabilities</c> from <see cref="MobileCapabilities"/> and take every flag from the port they
/// registered, so the set tested here is the one both packages put into the container.
/// </summary>
public class MobileCapabilityTests
{
    [Fact]
    public void APhoneWithNotifications_DeclaresThemAndNothingItCannotDo()
    {
        ICapabilityService phone = new MobileCapabilities(notifications: true);

        Assert.Equal(
          Capability.OpenLink | Capability.Clipboard | Capability.PickFiles | Capability.Notifications,
          phone.Supported);
        Assert.True(phone.IsAvailable(Capability.Notifications));
        Assert.True(phone.IsAvailable(Capability.OpenLink | Capability.Clipboard));
        Assert.False(phone.IsAvailable(Capability.Share));
        Assert.False(phone.IsAvailable(Capability.TakePhoto));
        Assert.True(phone.IsAvailable(Capability.None));
    }

    [Fact]
    public void APhoneWithThePorts_DeclaresShareAndCamera()
    {
        ICapabilityService phone = new MobileCapabilities(notifications: true, share: true, takePhoto: true);

        Assert.Equal(
          Capability.OpenLink | Capability.Clipboard | Capability.PickFiles
          | Capability.Notifications | Capability.Share | Capability.TakePhoto,
          phone.Supported);
        Assert.True(phone.IsAvailable(Capability.Share));
        Assert.True(phone.IsAvailable(Capability.TakePhoto));
    }

    [Fact]
    public void APhoneWithoutThePorts_DeclaresNeither()
    {
        ICapabilityService phone = new MobileCapabilities(notifications: true, share: false, takePhoto: false);

        Assert.False(phone.IsAvailable(Capability.Share));
        Assert.False(phone.IsAvailable(Capability.TakePhoto));
    }

    [Fact]
    public void Notifications_FollowThePort()
    {
        ICapabilityService silent = new MobileCapabilities(notifications: false);

        Assert.False(silent.IsAvailable(Capability.Notifications));
        Assert.True(silent.IsAvailable(Capability.OpenLink | Capability.Clipboard | Capability.PickFiles));
    }

    [Fact]
    public void Registration_ReplacesTheDesktopSet()
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();

        // What AddKeelAndroid and AddKeelWeb do, minus the platform ports they bind.
        services.AddKeelMobileCapabilities(new MobileCapabilities(notifications: true, share: true, takePhoto: true));

        using var provider = services.BuildServiceProvider();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ICapabilityService));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(DesktopCapabilities));

        ICapabilityService capabilities = provider.GetRequiredService<ICapabilityService>();

        Assert.IsType<MobileCapabilities>(capabilities);
        Assert.True(capabilities.IsAvailable(Capability.Notifications));
        Assert.True(capabilities.IsAvailable(Capability.Share | Capability.TakePhoto));
    }

    [Fact]
    public void Desktop_KeepsTheStubsAndHidesShareAndCamera()
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopShareService>(provider.GetRequiredService<IShareService>());
        Assert.IsType<NoopPhotoService>(provider.GetRequiredService<IPhotoService>());

        ICapabilityService capabilities = provider.GetRequiredService<ICapabilityService>();

        Assert.IsType<DesktopCapabilities>(capabilities);
        Assert.False(capabilities.IsAvailable(Capability.Share));
        Assert.False(capabilities.IsAvailable(Capability.TakePhoto));
    }
}
