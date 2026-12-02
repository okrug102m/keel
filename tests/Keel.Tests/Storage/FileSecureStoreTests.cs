
namespace Keel.Tests;

[Collection(KeelRuntimeSharedState.Name)]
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

    [Fact]
    public async Task UnavailableSecret_AnswersNullAndReportsOnce()
    {
        var time = new ManualTimeProvider();
        var errors = new List<Exception>();
        using var runtime = RuntimeScope.With(timeProvider: time, unhandledError: errors.Add);

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var storage = new FileAppStorage(folder);
        var store = new ProtectedSecretStore(storage, new SecretProtectorStub());
        await store.SetAsync("session", "token");

        var path = Path.Combine(folder, "secrets", "session");
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = store.GetAsync("session").AsTask();
        Assert.False(read.IsCompleted, "The read must wait for a retry while the file is locked.");
        time.Advance(TimeSpan.FromSeconds(6));

        Assert.Null(await read);
        Assert.Single(errors);
        Assert.IsType<IOException>(errors[0]);
    }

    [Fact]
    public async Task UnavailableSecret_WithThrowingHandler_StillAnswersNull()
    {
        var time = new ManualTimeProvider();
        using var runtime = RuntimeScope.With(
          timeProvider: time,
          unhandledError: _ => throw new InvalidOperationException("The application sink failed."));

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var storage = new FileAppStorage(folder);
        var store = new ProtectedSecretStore(storage, new SecretProtectorStub());
        await store.SetAsync("session", "token");

        var path = Path.Combine(folder, "secrets", "session");
        using var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);

        var read = store.GetAsync("session").AsTask();
        time.Advance(TimeSpan.FromSeconds(6));

        Assert.Null(await read);
    }

    [Fact]
    public async Task MissingSecret_AnswersNullWithoutReporting()
    {
        var errors = new List<Exception>();
        using var runtime = RuntimeScope.With(unhandledError: errors.Add);

        var folder = NewFolder();
        _ = Directory.CreateDirectory(folder);
        var store = new ProtectedSecretStore(new FileAppStorage(folder), new SecretProtectorStub());

        Assert.Null(await store.GetAsync("session"));
        Assert.Empty(errors);
    }
}
