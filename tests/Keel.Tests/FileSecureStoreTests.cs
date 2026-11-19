using Keel.Abstractions;
using Keel.Services;

namespace Keel.Tests;

public class FileSecureStoreTests : SecureStoreBehaviorTests
{
    protected override IAppStorage CreateRawStorage() => new FileAppStorage(NewFolder());

    protected override ISecureStore CreateStore(IAppStorage storage, ISecretProtector protector) =>
      new ProtectedSecretStore(storage, protector);

    [Fact]
    public async Task Secret_IsAFileOfTheApplicationDataFolder()
    {
        var folder = NewFolder();
        var store = new ProtectedSecretStore(new FileAppStorage(folder), new SecretProtectorStub());

        await store.SetAsync("account/session", "token");

        Assert.True(File.Exists(Path.Combine(folder, "secrets", "account", "session")));
    }

    [Fact]
    public async Task SecretFile_IsReadableOnlyByItsOwner()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var folder = NewFolder();
        var store = new ProtectedSecretStore(new FileAppStorage(folder), new SecretProtectorStub());

        await store.SetAsync("session", "token");

        var mode = File.GetUnixFileMode(Path.Combine(folder, "secrets", "session"));

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, mode);
    }
}
