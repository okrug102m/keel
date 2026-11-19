using Keel.Abstractions;
using Keel.Services;

namespace Keel.Tests;

public class WebSecureStoreTests : SecureStoreBehaviorTests
{
    private WebStorageStub? _web;

    /// <summary>localStorage of the page the store writes into.</summary>
    private WebStorageStub Web => _web ??= new WebStorageStub();

    protected override IAppStorage CreateRawStorage() => new WebAppStorage(Web);

    protected override ISecureStore CreateStore(IAppStorage storage, ISecretProtector protector) =>
      new ProtectedSecretStore(storage, protector);

    [Fact]
    public async Task Payload_LivesInTheApplicationDataRootOfThePage()
    {
        var store = CreateStore();

        await store.SetAsync("session", "token");

        Assert.True(Web.Items.ContainsKey("app/appdata/secrets/session"));
        Assert.DoesNotContain("token", Web.Items["app/appdata/secrets/session"]);
    }

    [Fact]
    public async Task PageThatRefusesWrites_KeepsNothingAndDoesNotThrow()
    {
        _web = new WebStorageStub { RefusesWrites = true };
        var store = CreateStore();

        await store.SetAsync("session", "token");
        await store.RemoveAsync("session");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task PageThatRefusesWrites_AnswersFalseOnTrySet()
    {
        _web = new WebStorageStub { RefusesWrites = true };
        var store = CreateStore();

        Assert.False(await store.TrySetAsync("session", "token"));
    }

    [Fact]
    public async Task PageWithoutSubtleCrypto_AnswersFalseOnTrySet()
    {
        var store = CreateStore(new WebCryptoSecretProtector(
          () => true,
          new WebCryptoPageStub { HasSubtle = false }));

        Assert.False(store.IsSupported);
        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Empty(Web.Items);
    }

    [Fact]
    public async Task ProtectorThatCannotEncrypt_AnswersFalseOnTrySet()
    {
        var store = CreateStore(new SecretProtectorStub { RefusesProtect = true });

        Assert.True(store.IsSupported);
        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Empty(Web.Items);
    }
}
