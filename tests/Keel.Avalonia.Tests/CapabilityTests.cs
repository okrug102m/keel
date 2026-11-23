using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Behaviors;
using Keel.Models;
using Keel.Services;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// A screen asks what the application can do instead of which platform it was built for, so the same markup
/// hides a share button on the desktop and shows it on a phone.
/// </summary>
public class CapabilityTests
{
    [Fact]
    public void Root_PublishesWhatTheContainerDeclares() => AvaloniaTestHost.Run(() =>
    {
        var child = new Border();
        var root = new ApplicationRoot { Content = child };
        var window = AvaloniaTestHost.Show(root, 400, 300);

        root.Attach(Container(Capability.Share));

        Assert.Equal(Capability.Share, Capabilities.GetSupported(child));
        Assert.True(Capabilities.Supports(child, Capability.Share));
        Assert.False(Capabilities.Supports(child, Capability.OpenLink));

        window.Close();
    });

    [Fact]
    public void VisibleWhen_HidesWhatTheApplicationCannot() => AvaloniaTestHost.Run(() =>
    {
        var button = new Border();
        VisibleWhen.SetCapability(button, Capability.Share);
        var root = new ApplicationRoot { Content = button };

        var window = AvaloniaTestHost.Show(root, 400, 300);

        // Nothing is registered, so nothing is claimed and the part stays hidden.
        Assert.False(button.IsVisible);

        Capabilities.SetSupported(root, Capability.Share | Capability.OpenLink);

        Assert.True(button.IsVisible);

        Capabilities.SetSupported(root, Capability.OpenLink);

        Assert.False(button.IsVisible);

        window.Close();
    });

    [Fact]
    public void VisibleWhen_NeedsEveryFlagOfTheFeature() => AvaloniaTestHost.Run(() =>
    {
        var part = new Border();
        VisibleWhen.SetCapability(part, Capability.Share | Capability.PickFiles);
        var root = new ApplicationRoot { Content = part };

        var window = AvaloniaTestHost.Show(root, 400, 300);

        Capabilities.SetSupported(root, Capability.Share);
        Assert.False(part.IsVisible);

        Capabilities.SetSupported(root, Capability.Share | Capability.PickFiles);
        Assert.True(part.IsVisible);

        window.Close();
    });

    [Fact]
    public void DesktopCapabilities_OfferLinksFilesAndTheClipboardOnly()
    {
        ICapabilityService desktop = new DesktopCapabilities();

        Assert.True(desktop.IsAvailable(Capability.OpenLink));
        Assert.True(desktop.IsAvailable(Capability.Clipboard));
        Assert.True(desktop.IsAvailable(Capability.OpenLink | Capability.Clipboard));
        Assert.False(desktop.IsAvailable(Capability.Share));
        Assert.False(desktop.IsAvailable(Capability.TakePhoto));
        Assert.False(desktop.IsAvailable(Capability.OpenLink | Capability.Share));
        Assert.True(desktop.IsAvailable(Capability.None));
    }

    private static ServiceProvider Container(Capability supported)
    {
        var services = new ServiceCollection();

        services.AddSingleton<ICapabilityService>(new StatedCapabilities(supported));

        return services.BuildServiceProvider();
    }

    private sealed class StatedCapabilities(Capability supported) : ICapabilityService
    {
        public Capability Supported => supported;
    }
}
