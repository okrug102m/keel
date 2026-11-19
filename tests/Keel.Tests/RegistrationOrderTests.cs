using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The policy of the heads: a registration of the application answers, whether it was made before the call to
/// <c>AddKeel*</c> or after it, and the default of Keel answers only when the application named nothing.
/// </summary>
/// <remarks>
/// The web, Android and iOS heads are built for the browser and the mobile targets and cannot be referenced from
/// a plain test host. Their registration files have no platform type in them and are compiled into this project,
/// so the loop below drives the very code those packages run.
/// </remarks>
public class RegistrationOrderTests
{
    [Theory]
    [InlineData(typeof(ImmediateUiDispatcher))]
    [InlineData(typeof(JsonWindowPlacementStore))]
    [InlineData(typeof(UnsupportedDialogHost))]
    [InlineData(typeof(UnsupportedPictureInPictureHost))]
    [InlineData(typeof(NoopNotificationService))]
    [InlineData(typeof(NoopPermissionService))]
    [InlineData(typeof(NoopConnectivityService))]
    [InlineData(typeof(NoopSecureStore))]
    [InlineData(typeof(ProtectedSecretStore))]
    [InlineData(typeof(NoopMediaBlobStore))]
    [InlineData(typeof(NoopShareService))]
    [InlineData(typeof(NoopPhotoService))]
    [InlineData(typeof(NoopBackgroundSession))]
    [InlineData(typeof(BackRouter))]
    public void CoreDefault_CarriesTheMarker(Type implementation) =>
      Assert.True(typeof(IKeelDefault).IsAssignableFrom(implementation));

    [Theory]
    [InlineData(typeof(ApplicationUiDispatcher))]
    [InlineData(typeof(ApplicationNotifications))]
    [InlineData(typeof(ApplicationMediaStore))]
    public void ApplicationImplementation_DoesNotCarryTheMarker(Type implementation) =>
      Assert.False(typeof(IKeelDefault).IsAssignableFrom(implementation));

    [Fact]
    public void RawDescriptorOfADefault_BelongsToWhoeverRegistersIt()
    {
        // The type carries the marker, but a descriptor an application wrote is not the descriptor of a head:
        // only the call of the head tags it, which is what lets an application use a type Keel ships itself.
        Assert.False(KeelDefaults.IsDefault(
          ServiceDescriptor.Singleton<INotificationService, NoopNotificationService>()));

        Assert.False(KeelDefaults.IsDefault(
          ServiceDescriptor.Singleton<INotificationService, ApplicationNotifications>()));
    }

    [Fact]
    public void HeadFactory_IsTaggedSoALaterHeadCanReplaceIt()
    {
        var services = new ServiceCollection();

        services.ReplaceKeelDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => new ApplicationNotifications()));

        Assert.True(KeelDefaults.IsDefault(services[0]));
    }

    [Fact]
    public void ForcedRegistration_ReplacesTheApplication()
    {
        var application = new ApplicationNotifications();
        var services = new ServiceCollection();
        services.AddSingleton<INotificationService>(application);

        services.ForceKeelDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => new NoopNotificationService()));

        using var provider = services.BuildServiceProvider();

        var resolved = provider.GetRequiredService<INotificationService>();

        Assert.NotSame(application, resolved);
        Assert.IsType<NoopNotificationService>(resolved);
    }

    [Fact]
    public void PlatformDefault_StaysWhenTheDesktopHeadIsRegisteredAfterIt()
    {
        var platform = new ApplicationNotifications();

        var forward = new ServiceCollection();
        forward.ReplaceDesktopDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => new ApplicationNotifications()));
        forward.ReplacePlatformDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => platform));

        using (var provider = forward.BuildServiceProvider())
        {
            Assert.Same(platform, provider.GetRequiredService<INotificationService>());
        }

        var backward = new ServiceCollection();
        backward.ReplacePlatformDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => platform));
        backward.ReplaceDesktopDefault(
          ServiceDescriptor.Singleton<INotificationService>(_ => new ApplicationNotifications()));

        using (var provider = backward.BuildServiceProvider())
        {
            Assert.Same(platform, provider.GetRequiredService<INotificationService>());
        }
    }

    [Fact]
    public void ApplicationRegistration_BeatsBothLayersInEitherOrder()
    {
        var application = new ApplicationNotifications();
        var platform = new ApplicationNotifications();
        var desktop = new ApplicationNotifications();

        var before = new ServiceCollection();
        before.AddSingleton<INotificationService>(application);
        before.ReplaceDesktopDefault(ServiceDescriptor.Singleton<INotificationService>(_ => desktop));
        before.ReplacePlatformDefault(ServiceDescriptor.Singleton<INotificationService>(_ => platform));

        using (var provider = before.BuildServiceProvider())
        {
            Assert.Same(application, provider.GetRequiredService<INotificationService>());
        }

        var after = new ServiceCollection();
        after.ReplaceDesktopDefault(ServiceDescriptor.Singleton<INotificationService>(_ => desktop));
        after.ReplacePlatformDefault(ServiceDescriptor.Singleton<INotificationService>(_ => platform));
        after.AddSingleton<INotificationService>(application);

        using (var provider = after.BuildServiceProvider())
        {
            Assert.Same(application, provider.GetRequiredService<INotificationService>());
        }
    }

    [Fact]
    public void AddKeel_LeavesTheApplicationInCharge()
    {
        foreach (var port in CorePorts)
        {
            AssertApplicationWins(port, services => services.AddKeel(typeof(RegistrationOrderTests).Assembly));
        }
    }

    [Fact]
    public void WebHead_LeavesTheApplicationInCharge()
    {
        foreach (var port in WebPortCases)
        {
            AssertApplicationWins(port, services => WebPortRegistration.Register(services, CreateWebPorts()));
        }
    }

    [Fact]
    public void AndroidHead_LeavesTheApplicationInCharge()
    {
        foreach (var port in AndroidReplaceablePorts)
        {
            AssertApplicationWins(port, services => AndroidPortRegistration.Register(services, CreateAndroidPorts()));
        }
    }

    [Fact]
    public void IosHead_LeavesTheApplicationInCharge()
    {
        foreach (var port in IosReplaceablePorts)
        {
            AssertApplicationWins(port, services => IosPortRegistration.Register(services, CreateIosPorts()));
        }
    }

    [Fact]
    public void AndroidHead_KeepsItsBoundPorts()
    {
        foreach (var port in AndroidForcedPorts)
        {
            AssertHeadWins(port, services => AndroidPortRegistration.Register(services, CreateAndroidPorts()));
        }
    }

    [Fact]
    public void IosHead_KeepsTheNotificationService() =>
      AssertHeadWins(
        new Port(typeof(INotificationService), new ApplicationNotifications()),
        services => IosPortRegistration.Register(services, CreateIosPorts()));

    [Fact]
    public void WebHead_AnswersWhenTheApplicationNamesNothing()
    {
        var services = new ServiceCollection();

        WebPortRegistration.Register(services, CreateWebPorts());

        using var provider = services.BuildServiceProvider();

        Assert.IsType<ApplicationDialogHost>(provider.GetRequiredService<IDialogHost>());
        Assert.IsType<ApplicationNotifications>(provider.GetRequiredService<INotificationService>());
        Assert.IsType<NoopMediaBlobStore>(provider.GetRequiredService<IMediaBlobStore>());
        Assert.IsType<ApplicationStorage>(provider.GetRequiredService<IAppStorage>());
        Assert.Single(services, descriptor => descriptor.ServiceType == typeof(INotificationService));
    }

    private static Port[] CorePorts =>
    [
        new(typeof(IUiDispatcher), new ApplicationUiDispatcher()),
        new(typeof(IWindowPlacementStore), new ApplicationWindowPlacement()),
        new(typeof(IDialogHost), new ApplicationDialogHost()),
        new(typeof(IPictureInPictureHost), new ApplicationPictureInPictureHost()),
        new(typeof(INotificationService), new ApplicationNotifications()),
        new(typeof(IPermissionService), new ApplicationPermissions()),
        new(typeof(IConnectivityService), new ApplicationConnectivity()),
        new(typeof(ISecureStore), new ApplicationSecureStore()),
        new(typeof(IMediaBlobStore), new ApplicationMediaStore()),
        new(typeof(IShareService), new ApplicationShare()),
        new(typeof(IPhotoService), new ApplicationPhoto()),
        new(typeof(IBackgroundSession), new ApplicationBackgroundSession()),
    ];

    private static Port[] WebPortCases =>
    [
        new(typeof(IDialogHost), new ApplicationDialogHost()),
        new(typeof(INotificationService), new ApplicationNotifications()),
        new(typeof(IWindowPlacementStore), new ApplicationWindowPlacement()),
        new(typeof(IShareService), new ApplicationShare()),
        new(typeof(IPhotoService), new ApplicationPhoto()),
        new(typeof(ICapabilityService), new ApplicationCapabilities()),
        new(typeof(IPermissionService), new ApplicationPermissions()),
        new(typeof(IConnectivityService), new ApplicationConnectivity()),
        new(typeof(IWebStorage), new ApplicationWebStorage()),
        new(typeof(IMediaBlobStore), new ApplicationMediaStore()),
        new(typeof(IAppStorage), new ApplicationStorage()),
        new(typeof(ISettingsStore), new ApplicationSettings()),
        new(typeof(ISecureStore), new ApplicationSecureStore()),
        new(typeof(IBackRouter), new ApplicationBackRouter()),
    ];

    private static Port[] AndroidReplaceablePorts =>
    [
        new(typeof(IPermissionService), new ApplicationPermissions()),
        new(typeof(IConnectivityService), new ApplicationConnectivity()),
        new(typeof(IShareService), new ApplicationShare()),
        new(typeof(IPhotoService), new ApplicationPhoto()),
        new(typeof(ICapabilityService), new ApplicationCapabilities()),
        new(typeof(IAppStorage), new ApplicationStorage()),
        new(typeof(ISecureStore), new ApplicationSecureStore()),
    ];

    private static Port[] AndroidForcedPorts =>
    [
        new(typeof(IPictureInPictureHost), new ApplicationPictureInPictureHost()),
        new(typeof(INotificationService), new ApplicationNotifications()),
        new(typeof(IBackgroundSession), new ApplicationBackgroundSession()),
    ];

    private static Port[] IosReplaceablePorts =>
    [
        new(typeof(IPermissionService), new ApplicationPermissions()),
        new(typeof(ISecureStore), new ApplicationSecureStore()),
    ];

    private static void AssertApplicationWins(Port port, Action<IServiceCollection> head)
    {
        var before = new ServiceCollection();
        before.AddSingleton(port.ServiceType, port.Application);
        head(before);

        using (var provider = before.BuildServiceProvider())
        {
            Assert.True(
              ReferenceEquals(port.Application, provider.GetRequiredService(port.ServiceType)),
              port.ServiceType.Name);
        }

        var after = new ServiceCollection();
        head(after);
        after.AddSingleton(port.ServiceType, port.Application);

        using (var provider = after.BuildServiceProvider())
        {
            Assert.True(
              ReferenceEquals(port.Application, provider.GetRequiredService(port.ServiceType)),
              port.ServiceType.Name);
        }
    }

    private static void AssertHeadWins(Port port, Action<IServiceCollection> head)
    {
        // The head replaces what it finds, so a registration the application made before the call is gone. A
        // registration made after the call is the last descriptor of the service type and wins by the ordinary
        // rule of the container — the head cannot forbid it, and does not try.
        var services = new ServiceCollection();
        services.AddSingleton(port.ServiceType, port.Application);
        head(services);

        using var provider = services.BuildServiceProvider();

        Assert.False(
          ReferenceEquals(port.Application, provider.GetRequiredService(port.ServiceType)),
          port.ServiceType.Name);
    }

    private static WebPorts CreateWebPorts() => new(
      DialogHost: _ => new ApplicationDialogHost(),
      Notifications: _ => new ApplicationNotifications(),
      WindowPlacement: _ => new ApplicationWindowPlacement(),
      Share: _ => new ApplicationShare(),
      Photo: _ => new ApplicationPhoto(),
      Capabilities: _ => new ApplicationCapabilities(),
      Permissions: _ => new ApplicationPermissions(),
      Connectivity: _ => new ApplicationConnectivity(),
      WebStorage: _ => new ApplicationWebStorage(),
      AppStorage: _ => new ApplicationStorage(),
      SettingsStore: _ => new ApplicationSettings(),
      SecureStore: _ => new ApplicationSecureStore(),
      BackRouter: _ => new ApplicationBackRouter());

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

    private static IosPorts CreateIosPorts() => new(
      Notifications: new ApplicationNotifications(),
      Permissions: new ApplicationPermissions(),
      SecureStore: new ApplicationSecureStore());

    private sealed record Port(Type ServiceType, object Application);
}
