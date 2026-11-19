using Keel.Services;

namespace Keel.Tests;

/// <summary>
/// The answer the WebCrypto protector gives before a secure store promises anything: a page has WebCrypto only in
/// a secure context, and the bridge is imported asynchronously, so the answer is <c>false</c> until the page has
/// said otherwise and the first answer is the one that stays.
/// </summary>
/// <remarks>
/// The bridge is the only part replaced: <see cref="WebCryptoSecretProtector"/> itself decides when to ask, what
/// to keep and what a page without <c>crypto.subtle</c> does to a write.
/// </remarks>
public class WebCryptoSecretProtectorTests
{
    [Fact]
    public void PageWithoutSubtleCrypto_IsNotSupported()
    {
        var protector = CreateProtector(new WebCryptoPageStub { HasSubtle = false });

        Assert.False(protector.IsSupported);
    }

    [Fact]
    public void PageWithSubtleCrypto_IsSupported()
    {
        var protector = CreateProtector(new WebCryptoPageStub { HasSubtle = true });

        Assert.True(protector.IsSupported);
    }

    [Fact]
    public void BeforeTheBridgeIsReady_TheAnswerIsFalse()
    {
        var page = new WebCryptoPageStub(pending: true) { HasSubtle = true };
        var protector = CreateProtector(page);

        Assert.False(protector.IsSupported);
        Assert.Equal(0, page.Questions);

        page.Complete();

        Assert.True(protector.IsSupported);
        Assert.Equal(1, page.Questions);
    }

    [Fact]
    public void Answer_IsCachedOnceTheBridgeHasAnswered()
    {
        var page = new WebCryptoPageStub { HasSubtle = true };
        var protector = CreateProtector(page);

        Assert.True(protector.IsSupported);
        Assert.True(protector.IsSupported);

        page.HasSubtle = false;

        Assert.True(protector.IsSupported);
        Assert.Equal(1, page.Questions);
    }

    [Fact]
    public void HeadThatIsNotAPage_IsNotSupported()
    {
        var page = new WebCryptoPageStub { HasSubtle = true };
        var protector = new WebCryptoSecretProtector(() => false, page);

        Assert.False(protector.IsSupported);
        Assert.Equal(0, page.Questions);
    }

    [Fact]
    public void BridgeThatFails_AnswersFalseAndIsAskedAgain()
    {
        var page = new WebCryptoPageStub { HasSubtle = true, Throws = true };
        var protector = CreateProtector(page);

        Assert.False(protector.IsSupported);
        Assert.False(protector.IsSupported);

        page.Throws = false;

        Assert.True(protector.IsSupported);
        Assert.Equal(3, page.Questions);
    }

    [Fact]
    public async Task PageWithoutSubtleCrypto_RefusesTheWrite()
    {
        var storage = new WebStorageStub();
        var store = new ProtectedSecretStore(
          new WebAppStorage(storage),
          CreateProtector(new WebCryptoPageStub { HasSubtle = false }));

        Assert.False(store.IsSupported);
        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Null(await store.GetAsync("session"));
        Assert.Empty(storage.Items);
    }

    private static WebCryptoSecretProtector CreateProtector(WebCryptoPageStub page) => new(() => true, page);
}

/// <summary>
/// The page of the bridge replaced by its two answers: whether the module is imported and whether the page exposes
/// <c>crypto.subtle</c>.
/// </summary>
internal sealed class WebCryptoPageStub : IWebCryptoPage
{
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Creates the page; the module of the bridge is imported unless <paramref name="pending"/> is set.</summary>
    /// <param name="pending">Leaves the import unfinished until <see cref="Complete"/>.</param>
    public WebCryptoPageStub(bool pending = false)
    {
        if (!pending)
        {
            Complete();
        }
    }

    /// <summary>Whether the page exposes <c>crypto.subtle</c>.</summary>
    public bool HasSubtle { get; set; }

    /// <summary>Raises instead of answering, like a call that cannot reach the page.</summary>
    public bool Throws { get; set; }

    /// <summary>How many times the protector asked about <c>crypto.subtle</c>.</summary>
    public int Questions { get; private set; }

    /// <inheritdoc />
    public Task Ready => _ready.Task;

    /// <inheritdoc />
    public bool HasSubtleCrypto()
    {
        Questions++;

        return Throws
          ? throw new InvalidOperationException("The page did not answer.")
          : HasSubtle;
    }

    /// <summary>Finishes the import of the module of the bridge.</summary>
    public void Complete() => _ready.TrySetResult();
}
