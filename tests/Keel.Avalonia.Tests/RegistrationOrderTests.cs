using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Keel.Tests;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The policy of the desktop head: a registration of the application answers, whether it was made before
/// <c>AddKeelAvalonia</c> or after it, and the defaults of the desktop answer only when the application named
/// nothing.
/// </summary>
public class RegistrationOrderTests
{
    [Theory]
    [InlineData(typeof(UiDispatcher))]
    [InlineData(typeof(DialogHost))]
    [InlineData(typeof(OverlayDialogHost))]
    [InlineData(typeof(WindowService))]
    [InlineData(typeof(DesktopCapabilities))]
    [InlineData(typeof(DesktopPermissionService))]
    [InlineData(typeof(FileMediaBlobStore))]
    [InlineData(typeof(FileAppStorage))]
    [InlineData(typeof(FileSettingsStore))]
    [InlineData(typeof(ConnectivityService))]
    [InlineData(typeof(ProtectedSecretStore))]
    [InlineData(typeof(MacKeychainSecretStore))]
    public void DesktopDefault_CarriesTheMarker(Type implementation) =>
      Assert.True(typeof(IKeelDefault).IsAssignableFrom(implementation));

    [Fact]
    public void AddKeelAvalonia_LeavesTheApplicationInCharge()
    {
        foreach (var port in Ports)
        {
            AssertApplicationWins(port);
        }
    }

    [Fact]
    public void AndroidHeadBeforeTheDesktopHead_KeepsItsPorts()
    {
        var services = new ServiceCollection();

        // ConfigureServices runs first and calls AddKeelAndroid; the framework adds AddKeelAvalonia after it.
        AndroidPortRegistration.Register(services, CreateAndroidPorts());
        _ = services.AddKeelAvalonia(typeof(RegistrationOrderTests).Assembly);

        using var provider = services.BuildServiceProvider();

        Assert.IsType<ApplicationPictureInPictureHost>(provider.GetRequiredService<IPictureInPictureHost>());
        Assert.IsType<ApplicationNotifications>(provider.GetRequiredService<INotificationService>());
        Assert.IsType<ApplicationBackgroundSession>(provider.GetRequiredService<IBackgroundSession>());
        Assert.IsType<ApplicationPermissions>(provider.GetRequiredService<IPermissionService>());
        Assert.IsType<ApplicationConnectivity>(provider.GetRequiredService<IConnectivityService>());
        Assert.IsType<ApplicationCapabilities>(provider.GetRequiredService<ICapabilityService>());
        Assert.IsType<ApplicationStorage>(provider.GetRequiredService<IAppStorage>());
        Assert.IsType<ApplicationSecureStore>(provider.GetRequiredService<ISecureStore>());

        // The ports Android did not name still come from the desktop, not from a stub of the core.
        Assert.IsType<DialogHost>(provider.GetRequiredService<IDialogHost>());
        Assert.IsType<UiDispatcher>(provider.GetRequiredService<IUiDispatcher>());
    }

    [Fact]
    public void AddKeelAvalonia_LeavesOneDescriptorPerPort()
    {
        var services = new ServiceCollection();
        _ = services.AddKeelAvalonia(typeof(RegistrationOrderTests).Assembly);

        foreach (var port in Ports)
        {
            Assert.Single(services, descriptor => descriptor.ServiceType == port.ServiceType);
        }
    }

    [Fact]
    public void AddKeelAvalonia_KeepsTheRegistrationOfTheApplicationAlone()
    {
        var application = new ApplicationStorage();
        var services = new ServiceCollection();
        services.AddSingleton<IAppStorage>(application);

        _ = services.AddKeelAvalonia(typeof(RegistrationOrderTests).Assembly);

        using var provider = services.BuildServiceProvider();

        Assert.Same(application, provider.GetRequiredService<IAppStorage>());
    }

    private static Port[] Ports =>
    [
        new(typeof(IUiDispatcher), new ApplicationUiDispatcher()),
        new(typeof(IWindowPlacementStore), new ApplicationWindowPlacement()),
        new(typeof(IDialogHost), new ApplicationDialogHost()),
        new(typeof(IWindowService), new ApplicationWindows()),
        new(typeof(IPictureInPictureHost), new ApplicationPictureInPictureHost()),
        new(typeof(INotificationService), new ApplicationNotifications()),
        new(typeof(IPermissionService), new ApplicationPermissions()),
        new(typeof(IConnectivityService), new ApplicationConnectivity()),
        new(typeof(ISecureStore), new ApplicationSecureStore()),
        new(typeof(IMediaBlobStore), new ApplicationMediaStore()),
        new(typeof(IShareService), new ApplicationShare()),
        new(typeof(IPhotoService), new ApplicationPhoto()),
        new(typeof(IBackgroundSession), new ApplicationBackgroundSession()),
        new(typeof(ICapabilityService), new ApplicationCapabilities()),
        new(typeof(IAppStorage), new ApplicationStorage()),
        new(typeof(ISettingsStore), new ApplicationSettings()),
        new(typeof(IBackRouter), new ApplicationBackRouter()),
    ];

    private static void AssertApplicationWins(Port port)
    {
        var before = new ServiceCollection();
        before.AddSingleton(port.ServiceType, port.Application);
        _ = before.AddKeelAvalonia(typeof(RegistrationOrderTests).Assembly);

        using (var provider = before.BuildServiceProvider())
        {
            Assert.True(
              ReferenceEquals(port.Application, provider.GetRequiredService(port.ServiceType)),
              port.ServiceType.Name);
        }

        var after = new ServiceCollection();
        _ = after.AddKeelAvalonia(typeof(RegistrationOrderTests).Assembly);
        after.AddSingleton(port.ServiceType, port.Application);

        using (var provider = after.BuildServiceProvider())
        {
            Assert.True(
              ReferenceEquals(port.Application, provider.GetRequiredService(port.ServiceType)),
              port.ServiceType.Name);
        }
    }

    private static AndroidPorts CreateAndroidPorts() => new(
      PictureInPicture: new ApplicationPictureInPictureHost(),
      Notifications: new ApplicationNotifications(),
      Background: _ => new ApplicationBackgroundSession(),
      Permissions: new ApplicationPermissions(),
      Connectivity: _ => new ApplicationConnectivity(),
      Share: new ApplicationShare(),
      Photo: new ApplicationPhoto(),
      Capabilities: new ApplicationCapabilities(),
      AppStorage: new ApplicationStorage(),
      SecureStore: _ => new ApplicationSecureStore());

    private sealed record Port(Type ServiceType, object Application);
}
