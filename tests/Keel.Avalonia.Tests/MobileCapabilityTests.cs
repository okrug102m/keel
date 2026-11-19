using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The capability set of a phone head. The Android head derives <c>AndroidCapabilities</c> from
/// <see cref="MobileCapabilities"/> and takes the notification flag from the port it registered, so the set
/// tested here is the one <c>AddKeelAndroid</c> puts into the container.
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

        // What AddKeelAndroid does, minus the activity the Android port needs.
        services.AddKeelMobileCapabilities(new MobileCapabilities(notifications: true));

        using var provider = services.BuildServiceProvider();

        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(ICapabilityService));
        Assert.DoesNotContain(services, descriptor => descriptor.ImplementationType == typeof(DesktopCapabilities));

        ICapabilityService capabilities = provider.GetRequiredService<ICapabilityService>();

        Assert.IsType<MobileCapabilities>(capabilities);
        Assert.True(capabilities.IsAvailable(Capability.Notifications));
    }
}
