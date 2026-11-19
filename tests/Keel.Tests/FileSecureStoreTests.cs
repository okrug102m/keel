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
    public async Task FolderWithoutWriteAccess_AnswersFalseOnTrySet()
    {
        // A root process ignores the mode bits, and Windows has no such mode.
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
        {
            return;
        }

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        const UnixFileMode readOnly = UnixFileMode.UserRead | UnixFileMode.UserExecute;
        File.SetUnixFileMode(folder, readOnly);

        try
        {
            var store = new ProtectedSecretStore(new FileAppStorage(folder), new SecretProtectorStub());

            Assert.False(await store.TrySetAsync("session", "token"));
        }
        finally
        {
            File.SetUnixFileMode(
              folder,
              UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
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
