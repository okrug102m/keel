using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Tests;

/// <summary>
/// The part every platform implementation of the network state shares: the initial value, one event per real
/// change and a platform subscription that lives exactly as long as somebody listens.
/// </summary>
public class ConnectivityTests
{
    [Fact]
    public void Base_StartsWithTheStateGivenAtConstruction()
    {
        Assert.True(new Probe(true).IsOnline);
        Assert.False(new Probe(false).IsOnline);
    }

    [Fact]
    public void Base_RaisesEveryChangeWithTheNewState()
    {
        var service = new Probe(true);
        var states = new List<bool>();

        service.ConnectivityChanged += (_, e) => states.Add(e.IsOnline);

        service.Report(false);
        service.Report(true);

        Assert.Equal(new[] { false, true }, states);
        Assert.True(service.IsOnline);
    }

    [Fact]
    public void Base_SkipsARepeatedAnswer()
    {
        var service = new Probe(false);
        var raised = 0;

        service.ConnectivityChanged += (_, _) => raised++;

        service.Report(false);
        service.Report(false);
        service.Report(true);
        service.Report(true);

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Base_SubscribesOnceForSeveralHandlers()
    {
        var service = new Probe(false);
        EventHandler<ConnectivityChangedEventArgs> first = (_, _) => { };
        EventHandler<ConnectivityChangedEventArgs> second = (_, _) => { };

        service.ConnectivityChanged += first;
        service.ConnectivityChanged += second;

        Assert.Equal(1, service.Started);

        service.ConnectivityChanged -= first;

        Assert.Equal(0, service.Stopped);

        service.ConnectivityChanged -= second;

        Assert.Equal(1, service.Stopped);
    }

    [Fact]
    public void Base_StopsDeliveringAfterUnsubscribe()
    {
        var service = new Probe(true);
        var raised = 0;
        EventHandler<ConnectivityChangedEventArgs> handler = (_, _) => raised++;

        service.ConnectivityChanged += handler;
        service.Report(false);
        service.ConnectivityChanged -= handler;
        service.Report(true);

        Assert.Equal(1, raised);
        Assert.Equal(1, service.Stopped);
    }

    [Fact]
    public void Base_SubscribesAgainWhenAHandlerComesBack()
    {
        var service = new Probe(true);
        EventHandler<ConnectivityChangedEventArgs> handler = (_, _) => { };

        service.ConnectivityChanged += handler;
        service.ConnectivityChanged -= handler;
        service.ConnectivityChanged += handler;

        Assert.Equal(2, service.Started);
        Assert.Equal(1, service.Stopped);
    }

    [Fact]
    public void Noop_ReportsUnsupportedAndFollowsNothing()
    {
        var service = new NoopConnectivityService();
        var raised = 0;
        EventHandler<ConnectivityChangedEventArgs> handler = (_, _) => raised++;

        // The event carries no source, so a subscription is accepted and dropped without a word.
        service.ConnectivityChanged += handler;
        service.ConnectivityChanged -= handler;

        Assert.False(service.IsSupported);
        Assert.True(service.IsOnline);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void AddKeel_RegistersTheNoopState()
    {
        using var provider = TestServices.Build();

        var service = provider.GetRequiredService<IConnectivityService>();

        Assert.IsType<NoopConnectivityService>(service);
        Assert.False(service.IsSupported);
    }

    /// <summary>
    /// A platform whose callbacks the test drives itself: the subscription hooks of the base class are the only
    /// part replaced.
    /// </summary>
    private sealed class Probe(bool isOnline) : ConnectivityServiceBase(isOnline)
    {
        public int Started { get; private set; }

        public int Stopped { get; private set; }

        public void Report(bool value) => Update(value);

        protected override void StartListening() => Started++;

        protected override void StopListening() => Stopped++;
    }
}
