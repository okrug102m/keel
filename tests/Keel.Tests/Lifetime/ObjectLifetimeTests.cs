using Keel.Services.Lifetime;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The shared mechanism behind every host: each hook runs once per event, the order is synchronous part then its
/// asynchronous part, and the token is cancelled only after the asynchronous destroy hook has returned.
/// </summary>
public class ObjectLifetimeTests
{
    [Fact]
    public async Task CreatedAsync_RunsBothPartsOnce()
    {
        var probe = new LifetimeProbe();
        using var lifetime = new ObjectLifetime(probe);

        await lifetime.CreatedAsync();
        await lifetime.CreatedAsync();

        Assert.Equal(["created", "createdAsync"], probe.Log);
        Assert.False(probe.CreatedTokenWasCancelled);
    }

    [Fact]
    public async Task PauseAsync_RunsOncePerPause_AndResumeRunsOnce()
    {
        var probe = new LifetimeProbe();
        using var lifetime = new ObjectLifetime(probe);

        await lifetime.PauseAsync();
        await lifetime.PauseAsync();

        Assert.Equal(["paused", "pausedAsync"], probe.Log);
        Assert.True(lifetime.IsPaused);

        Assert.True(lifetime.Resume());
        Assert.False(lifetime.Resume());

        await lifetime.PauseAsync();

        Assert.Equal(["paused", "pausedAsync", "resumed", "paused", "pausedAsync"], probe.Log);
    }

    [Fact]
    public async Task DestroyAndReleaseAsync_RunsBothPartsOnce_AndCancelsTheTokenAfterTheAsyncHook()
    {
        var probe = new LifetimeProbe();
        using var lifetime = new ObjectLifetime(probe);
        var token = lifetime.Token;

        await lifetime.DestroyAndReleaseAsync();
        await lifetime.DestroyAndReleaseAsync();

        Assert.Equal(["destroyed", "destroyAsync"], probe.Log);
        Assert.False(probe.DestroyTokenWasCancelled);
        Assert.True(token.IsCancellationRequested);
    }

    [Fact]
    public void Dispose_RunsDestroyOnce_AndIsIdempotent()
    {
        var probe = new LifetimeProbe();
        var lifetime = new ObjectLifetime(probe);
        var token = lifetime.Token;

        lifetime.Dispose();
        lifetime.Dispose();

        Assert.Equal(["destroyed"], probe.Log);
        Assert.True(token.IsCancellationRequested);
    }

    [Fact]
    public void Destroy_WhenTheHookThrows_PropagatesTheError_AndStillCancelsTheToken()
    {
        var probe = new LifetimeProbe { ThrowOnDestroy = true };
        var lifetime = new ObjectLifetime(probe);
        var token = lifetime.Token;

        try
        {
            Assert.Throws<InvalidOperationException>(lifetime.Destroy);

            Assert.Equal(1, probe.DestroyCalls);
            Assert.True(token.IsCancellationRequested);
        }
        finally
        {
            lifetime.Release();
        }
    }

    [Fact]
    public async Task PauseAsync_AfterDestroy_DoesNotRunTheAsyncHook()
    {
        var probe = new LifetimeProbe();
        var lifetime = new ObjectLifetime(probe);

        lifetime.Destroy();
        await lifetime.PauseAsync();

        Assert.DoesNotContain("pausedAsync", probe.Log);
        Assert.True(lifetime.IsDestroyed);

        lifetime.Release();
    }

    [Fact]
    public void Constructor_AttachesTheTokenAndTheScope()
    {
        var probe = new LifetimeProbe();
        using var services = new ServiceCollection().BuildServiceProvider();
        using var lifetime = new ObjectLifetime(probe, services);

        Assert.Equal(lifetime.Token, probe.LifetimeToken);
        Assert.Same(services, probe.Services);
    }

    public sealed class LifetimeProbe : ViewModel
    {
        public List<string> Log { get; } = [];

        public bool ThrowOnDestroy { get; init; }

        public int DestroyCalls { get; private set; }

        public bool CreatedTokenWasCancelled { get; private set; }

        public bool DestroyTokenWasCancelled { get; private set; }

        public override void OnCreated() => Log.Add("created");

        public override Task OnCreatedAsync(CancellationToken cancellationToken)
        {
            CreatedTokenWasCancelled = cancellationToken.IsCancellationRequested;
            Log.Add("createdAsync");

            return Task.CompletedTask;
        }

        public override void OnPause() => Log.Add("paused");

        public override Task OnPauseAsync(CancellationToken cancellationToken)
        {
            Assert.False(cancellationToken.IsCancellationRequested);
            Log.Add("pausedAsync");

            return Task.CompletedTask;
        }

        public override void OnResume() => Log.Add("resumed");

        public override void OnDestroy()
        {
            DestroyCalls++;
            Log.Add("destroyed");

            if (ThrowOnDestroy)
            {
                throw new InvalidOperationException("destroy hook failed");
            }
        }

        public override Task OnDestroyAsync(CancellationToken cancellationToken)
        {
            DestroyTokenWasCancelled = cancellationToken.IsCancellationRequested;
            Log.Add("destroyAsync");

            return Task.CompletedTask;
        }
    }
}
