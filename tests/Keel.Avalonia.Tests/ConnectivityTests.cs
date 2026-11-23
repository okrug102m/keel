using Keel.Abstractions;
using Keel.Extensions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The network state of the desktop: the initial answer of the operating system, one event per change even when
/// the platform repeats the callback, and an interface subscription that exists only while somebody listens.
/// </summary>
/// <remarks>
/// The platform port is the only part replaced: the de-duplication, the subscription and the registration are
/// the real code.
/// </remarks>
public class ConnectivityTests
{
    [Fact]
    public void Desktop_StartsFromThePlatformAnswer()
    {
        Assert.True(new ConnectivityService(new StatedNetwork(true)).IsOnline);
        Assert.False(new ConnectivityService(new StatedNetwork(false)).IsOnline);
    }

    [Fact]
    public void Desktop_FollowsThePlatformWhileSubscribed()
    {
        var network = new StatedNetwork(true);
        var service = new ConnectivityService(network);
        var states = new List<bool>();

        service.ConnectivityChanged += (_, e) => states.Add(e.IsOnline);

        network.Set(false);
        network.Set(true);

        Assert.Equal(new[] { false, true }, states);
        Assert.True(service.IsOnline);
    }

    [Fact]
    public void Desktop_SkipsTheRepeatedCallback()
    {
        var network = new StatedNetwork(false);
        var service = new ConnectivityService(network);
        var raised = 0;

        service.ConnectivityChanged += (_, _) => raised++;

        // One change of an interface produces more than one address event; the state did not change.
        network.Repeat();
        network.Set(true);
        network.Repeat();

        Assert.Equal(1, raised);
    }

    [Fact]
    public void Desktop_MarshalsTheCallbackToTheUiThread()
    {
        var network = new StatedNetwork(true);
        var dispatcher = new RecordingUiDispatcher();
        var service = new ConnectivityService(network, dispatcher);
        var states = new List<bool>();

        service.ConnectivityChanged += (_, e) => states.Add(e.IsOnline);

        // NetworkChange raises its callback on a thread of the system, not on the thread of the window.
        network.Set(false);

        Assert.Empty(states);
        Assert.Equal(1, dispatcher.Posted);

        dispatcher.RunPending();

        Assert.Equal(new[] { false }, states);
    }

    [Fact]
    public void Desktop_SubscribesToThePlatformOnlyWhileSubscribed()
    {
        var network = new StatedNetwork(true);
        var service = new ConnectivityService(network);
        EventHandler<ConnectivityChangedEventArgs> handler = (_, _) => { };

        Assert.Equal(0, network.Listeners);

        service.ConnectivityChanged += handler;

        Assert.Equal(1, network.Listeners);

        service.ConnectivityChanged -= handler;

        Assert.Equal(0, network.Listeners);
    }

    [Fact]
    public void Desktop_IgnoresThePlatformAfterUnsubscribe()
    {
        var network = new StatedNetwork(true);
        var service = new ConnectivityService(network);
        var raised = 0;
        EventHandler<ConnectivityChangedEventArgs> handler = (_, _) => raised++;

        service.ConnectivityChanged += handler;
        service.ConnectivityChanged -= handler;

        network.Set(false);

        Assert.Equal(0, raised);
        Assert.True(service.IsOnline);
    }

    [Fact]
    public void AddKeelAvalonia_RegistersTheDesktopNetwork() => AvaloniaTestHost.Run(() =>
    {
        var services = new ServiceCollection();
        services.AddKeelAvalonia();

        using var provider = services.BuildServiceProvider();

        Assert.IsType<ConnectivityService>(provider.GetRequiredService<IConnectivityService>());
    });

    /// <summary>
    /// The operating system as the test drives it: the address callback with the answer read back on demand.
    /// </summary>
    private sealed class StatedNetwork(bool isAvailable) : INetworkState
    {
        private EventHandler? _changed;

        public bool IsAvailable { get; set; } = isAvailable;

        public int Listeners => _changed?.GetInvocationList().Length ?? 0;

        public event EventHandler? Changed
        {
            add => _changed += value;
            remove => _changed -= value;
        }

        public void Set(bool available)
        {
            IsAvailable = available;
            _changed?.Invoke(this, EventArgs.Empty);
        }

        public void Repeat() => _changed?.Invoke(this, EventArgs.Empty);
    }
}
