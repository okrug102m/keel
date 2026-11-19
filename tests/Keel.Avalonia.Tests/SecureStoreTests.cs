using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The secure store of the desktop head: the choice of the platform, the file that backs it on Linux and Windows
/// and the honest refusal of a mechanism the current system does not have.
/// </summary>
/// <remarks>
/// The storage is the only part replaced: the platform store, the key rules and the “nothing throws” promise are
/// the real code. DPAPI itself is not called outside Windows, where the API only throws.
/// </remarks>
public class SecureStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(
      Path.GetTempPath(),
      "keel-desktop-secrets-" + Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (IOException)
        {
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Default_KeepsASecretOfTheDesktop()
    {
        var store = PlatformSecretStore.CreateDefault(new FileAppStorage(_folder));

        Assert.True(store.IsSupported);
        Assert.True(await store.TrySetAsync("session", "token"));

        Assert.Equal("token", await store.GetAsync("session"));

        await store.RemoveAsync("session");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task Default_KeepsTheSecretInTheApplicationDataFolder()
    {
        var store = PlatformSecretStore.CreateDefault(new FileAppStorage(_folder));

        await store.SetAsync("account/session", "token");

        if (OperatingSystem.IsMacOS())
        {
            // The Keychain keeps the value, not the folder.
            Assert.False(File.Exists(Path.Combine(_folder, "secrets", "account", "session")));
            return;
        }

        var path = Path.Combine(_folder, "secrets", "account", "session");

        Assert.True(File.Exists(path));

        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(path));
        }
    }

    [Fact]
    public void Dpapi_ReportsThePlatformItRunsOn()
    {
        var protector = new DpapiSecretProtector();

        Assert.Equal(OperatingSystem.IsWindows(), protector.IsSupported);
    }

    [Fact]
    public async Task Dpapi_RefusesWithoutThrowingOutsideWindows()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var protector = new DpapiSecretProtector();

        Assert.Null(await protector.ProtectAsync("session", "token"u8.ToArray()));
        Assert.Null(await protector.UnprotectAsync("session", "payload"u8.ToArray()));
    }

    [Fact]
    public async Task MacKeychain_RefusesWithoutTouchingTheSystemOutsideMacOs()
    {
        if (OperatingSystem.IsMacOS())
        {
            return;
        }

        var store = new MacKeychainSecretStore();

        Assert.False(store.IsSupported);

        await store.SetAsync("session", "token");
        await store.RemoveAsync("session");

        Assert.Null(await store.GetAsync("session"));
        Assert.False(await store.TrySetAsync("session", "token"));
    }

    [Fact]
    public void AddKeelAvalonia_RegistersTheSecureStoreAsASingleton()
    {
        var services = new ServiceCollection();
        _ = services.AddKeelAvalonia(typeof(SecureStoreTests).Assembly);
        using var provider = services.BuildServiceProvider();

        var store = provider.GetRequiredService<ISecureStore>();

        Assert.Same(store, provider.GetRequiredService<ISecureStore>());
        Assert.True(store.IsSupported);
    }
}
