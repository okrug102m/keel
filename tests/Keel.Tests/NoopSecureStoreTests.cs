using Keel.Abstractions;
using Keel.Extensions;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The secure store of a head that replaced nothing: the declaration is honest and the calls keep nothing, so an
/// application that asks for a token is not broken by the absence of a mechanism.
/// </summary>
public class NoopSecureStoreTests
{
    [Fact]
    public void IsNotSupported() => Assert.False(new NoopSecureStore().IsSupported);

    [Fact]
    public async Task KeepsNothing()
    {
        var store = new NoopSecureStore();

        Assert.Null(await store.GetAsync("session"));

        await store.SetAsync("session", "token");
        await store.RemoveAsync("session");

        Assert.Null(await store.GetAsync("session"));
    }

    [Fact]
    public async Task TrySet_AnswersFalseBecauseNothingIsKept()
    {
        var store = new NoopSecureStore();

        Assert.False(await store.TrySetAsync("session", "token"));
        Assert.Null(await store.GetAsync("session"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("../escape")]
    [InlineData("/rooted")]
    public async Task InvalidKey_RaisesLikeEveryStore(string key)
    {
        var store = new NoopSecureStore();

        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.GetAsync(key));
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.SetAsync(key, "token"));
        await Assert.ThrowsAnyAsync<ArgumentException>(async () => await store.RemoveAsync(key));
    }

    [Fact]
    public void AddKeel_RegistersTheNoopStore()
    {
        var services = new ServiceCollection();
        _ = services.AddKeel(typeof(NoopSecureStoreTests).Assembly);
        using var provider = services.BuildServiceProvider();

        Assert.IsType<NoopSecureStore>(provider.GetRequiredService<ISecureStore>());
    }
}
