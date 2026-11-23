using System.Text;
using Keel.Abstractions;
using Keel.Models;
using Keel.Services;

namespace Keel.Tests;

/// <summary>
/// Protector that stands in for the platform: a reversible transform that binds the payload to the key, the way
/// DPAPI entropy, the Android associated data and the WebCrypto associated data do.
/// </summary>
internal sealed class SecretProtectorStub : ISecretProtector
{
    /// <summary>Whether the mechanism is available.</summary>
    public bool IsSupported { get; init; } = true;

    /// <summary>Refuses to protect, like a system that locked its key store.</summary>
    public bool RefusesProtect { get; init; }

    /// <summary>Raises a platform failure instead of answering, like a system API that broke.</summary>
    public bool ThrowsOnProtect { get; init; }

    /// <summary>Refuses to recover, like a payload of another installation.</summary>
    public bool RefusesUnprotect { get; init; }

    /// <summary>Every key the store passed to <see cref="ProtectAsync"/>.</summary>
    public List<string> ProtectedKeys { get; } = [];

    /// <inheritdoc />
    public ValueTask<byte[]?> ProtectAsync(
      string key,
      ReadOnlyMemory<byte> secret,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ProtectedKeys.Add(key);

        if (ThrowsOnProtect)
        {
            throw new IOException("The platform refused to protect the value.");
        }

        if (RefusesProtect)
        {
            return new ValueTask<byte[]?>((byte[]?)null);
        }

        var payload = new byte[secret.Length + 1];
        payload[0] = Bind(key);
        secret.Span.CopyTo(payload.AsSpan(1));

        return new ValueTask<byte[]?>(payload);
    }

    /// <inheritdoc />
    public ValueTask<ReadOnlyMemory<byte>?> UnprotectAsync(
      string key,
      ReadOnlyMemory<byte> payload,
      CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (RefusesUnprotect || payload.Length == 0 || payload.Span[0] != Bind(key))
        {
            return new ValueTask<ReadOnlyMemory<byte>?>((ReadOnlyMemory<byte>?)null);
        }

        return new ValueTask<ReadOnlyMemory<byte>?>(new ReadOnlyMemory<byte>(payload[1..].ToArray()));
    }

    private static byte Bind(string key)
    {
        byte hash = 17;

        foreach (var character in key)
        {
            hash = (byte)((hash * 31) + character);
        }

        return hash;
    }
}

/// <summary>
/// Behavior every <see cref="ISecureStore"/> has to show: a missing value is <c>null</c>, a written value comes
/// back, a removed one does not, a broken payload reads as absent and an unsupported head keeps nothing.
/// </summary>
/// <remarks>
/// The platform part of each store is the only thing a test replaces: the key rules, the Base64 envelope and the
/// “nothing throws” promise are the real code of <see cref="ProtectedSecretStore"/>.
/// </remarks>
public abstract class SecureStoreBehaviorTests : IDisposable
{
    private readonly List<string> _folders = [];
    private IAppStorage? _storage;

    /// <summary>Storage under the store of this test.</summary>
    protected IAppStorage RawStorage => _storage ??= CreateRawStorage();

    /// <summary>Creates the storage the store writes into.</summary>
    /// <returns>Empty storage with its own place to keep files.</returns>
    protected abstract IAppStorage CreateRawStorage();

    /// <summary>Creates the store under test.</summary>
    /// <param name="storage">Storage the store writes into.</param>
    /// <param name="protector">Platform part of the store.</param>
    /// <returns>Store under test.</returns>
    protected abstract ISecureStore CreateStore(IAppStorage storage, ISecretProtector protector);

    /// <summary>Creates the store under test over the storage of this test.</summary>
    /// <param name="protector">Platform part of the store; a working stub by default.</param>
    /// <returns>Store under test.</returns>
    protected ISecureStore CreateStore(ISecretProtector? protector = null) =>
      CreateStore(RawStorage, protector ?? new SecretProtectorStub());

    /// <summary>Makes a folder path for this test; the folder itself is not created.</summary>
    /// <returns>Path under the temporary folder of the machine.</returns>
    protected string NewFolder()
    {
        var folder = Path.Combine(Path.GetTempPath(), "keel-secrets-" + Guid.NewGuid().ToString("N"));
        _folders.Add(folder);

        return folder;
    }

    /// <summary>Removes the folders of this test.</summary>
    public void Dispose()
    {
        foreach (var folder in _folders)
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }

        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task MissingKey_AnswersNull()
    {
        var store = CreateStore();

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task WrittenSecret_ComesBack()
    {
        var store = CreateStore();
        const string secret = "токен-42 ☕";

        await store.SetAsync("session", secret);

        Assert.Equal(secret, await store.GetAsync("session"));
    }

    [Fact]
    public async Task SecondWrite_ReplacesTheFirst()
    {
        var store = CreateStore();

        await store.SetAsync("session", "first");
        await store.SetAsync("session", "second");

        Assert.Equal("second", await store.GetAsync("session"));
    }

    [Fact]
    public async Task EmptySecret_IsDifferentFromNoSecret()
    {
        var store = CreateStore();

        await store.SetAsync("session", string.Empty);

        Assert.Equal(string.Empty, await store.GetAsync("session"));
    }

    [Fact]
    public async Task Remove_DropsTheSecret()
    {
        var store = CreateStore();

        await store.SetAsync("session", "token");
        await store.RemoveAsync("session");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task RemoveOfUnknownKey_IsNotAnError()
    {
        var store = CreateStore();

        await store.RemoveAsync("never-written");

        Assert.Null(await store.GetAsync("never-written"));
    }

    [Fact]
    public async Task Keys_DoNotShareAValue()
    {
        var store = CreateStore();

        await store.SetAsync("session", "one");
        await store.SetAsync("refresh", "two");

        Assert.Equal("one", await store.GetAsync("session"));
        Assert.Equal("two", await store.GetAsync("refresh"));
    }

    [Fact]
    public async Task PayloadCopiedToAnotherKey_ReadsAsAbsent()
    {
        var store = CreateStore();
        var protector = new SecretProtectorStub();
        var second = CreateStore(protector);

        await store.SetAsync("session", "token");
        await second.SetAsync("refresh", "token");

        var session = await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "secrets/session");
        await RawStorage.WriteTextAsync(AppStorageRoot.AppData, "secrets/refresh", session!);

        Assert.Null(await second.GetAsync("refresh"));
    }

    [Fact]
    public async Task BrokenPayload_ReadsAsAbsent()
    {
        var store = CreateStore();

        await RawStorage.WriteTextAsync(AppStorageRoot.AppData, "secrets/session", "this is not Base64");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task UnsupportedPlatform_ReportsFalseAndKeepsNothing()
    {
        var store = CreateStore(new SecretProtectorStub { IsSupported = false });

        Assert.False(store.IsSupported);
        Assert.Null(await store.GetAsync("session"));

        await store.SetAsync("session", "token");
        await store.RemoveAsync("session");

        Assert.Null(await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "secrets/session"));
    }

    [Fact]
    public async Task RefusalToProtect_KeepsNothing()
    {
        var protector = new SecretProtectorStub { RefusesProtect = true };
        var store = CreateStore(protector);

        await store.SetAsync("session", "token");

        Assert.Null(await store.GetAsync("session"));
        Assert.Null(await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "secrets/session"));
    }

    [Fact]
    public async Task RefusalToUnprotect_ReadsAsAbsent()
    {
        var store = CreateStore(new SecretProtectorStub { RefusesUnprotect = true });

        await store.SetAsync("session", "token");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task Store_PassesTheNormalizedKeyToTheProtector()
    {
        var protector = new SecretProtectorStub();
        var store = CreateStore(protector);

        await store.SetAsync("account\\session", "token");

        Assert.Equal("account/session", Assert.Single(protector.ProtectedKeys));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/rooted")]
    [InlineData("../escape")]
    [InlineData("a//b")]
    public async Task InvalidKey_Raises(string key)
    {
        var store = CreateStore();

        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.GetAsync(key));
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.SetAsync(key, "token"));
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.RemoveAsync(key));
    }

    [Fact]
    public async Task CancelledCall_Raises()
    {
        var store = CreateStore();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          async () => await store.SetAsync("session", "token", cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          async () => await store.GetAsync("session", cancellation.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
          async () => await store.RemoveAsync("session", cancellation.Token));
    }

    [Fact]
    public async Task StoredText_DoesNotContainTheSecret()
    {
        var store = CreateStore();

        await store.SetAsync("session", "plain-token");

        var text = await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "secrets/session");

        Assert.NotNull(text);
        Assert.DoesNotContain("plain-token", text);
    }

    [Fact]
    public async Task ProtectorRefusesARecord_TheStoreKeepsWorking()
    {
        var store = CreateStore();
        var payload = Convert.ToBase64String(Encoding.UTF8.GetBytes("garbage"));

        await RawStorage.WriteTextAsync(AppStorageRoot.AppData, "secrets/session", payload);

        Assert.Null(await store.GetAsync("session"));

        await store.SetAsync("session", "token");

        Assert.Equal("token", await store.GetAsync("session"));
    }

    [Fact]
    public async Task TrySet_AnswersTrueForAWrittenSecret()
    {
        var store = CreateStore();

        Assert.True(await store.TrySetAsync("session", "token"));
        Assert.Equal("token", await store.GetAsync("session"));
    }

    [Fact]
    public async Task TrySet_WithAProtectorThatAnswersNull_AnswersFalse()
    {
        var store = CreateStore(new SecretProtectorStub { RefusesProtect = true });

        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Null(await RawStorage.ReadTextAsync(AppStorageRoot.AppData, "secrets/session"));
    }

    [Fact]
    public async Task TrySet_OnAnUnsupportedPlatform_AnswersFalse()
    {
        var store = CreateStore(new SecretProtectorStub { IsSupported = false });

        Assert.False(await store.TrySetAsync("session", "token"));
    }

    [Fact]
    public async Task TrySet_WithAProtectorThatThrows_AnswersFalseInsteadOfRaising()
    {
        var store = CreateStore(new SecretProtectorStub { ThrowsOnProtect = true });

        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task Set_StillIgnoresTheAnswerOfAFailedWrite()
    {
        var store = CreateStore(new SecretProtectorStub { RefusesProtect = true });

        await store.SetAsync("session", "token");

        Assert.Null(await store.GetAsync("session"));
    }
}
