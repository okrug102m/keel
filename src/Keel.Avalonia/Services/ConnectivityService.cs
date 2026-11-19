using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="IConnectivityService"/> of the desktop: "online" means an interface is up with an address that is
/// not the loopback one.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()"/> answers the question, the
/// address event of <see cref="System.Net.NetworkInformation.NetworkChange"/> says when to ask it again, and the
/// base class drops the repeats: a single change of the Wi-Fi produces more than one callback. There is no timer
/// and no active probe, so a captive portal or a server that is down still counts as online — this is the state
/// of the link, not of the route to a particular host.
/// </para>
/// <para>
/// The initial value is read in the constructor, so <see cref="IConnectivityService.IsOnline"/> is already true
/// or false before the first handler is added. Nothing is subscribed until then.
/// </para>
/// </remarks>
public sealed class ConnectivityService : ConnectivityServiceBase, IKeelDefault
{
    private readonly INetworkState _network;

    /// <summary>
    /// Creates the service over the network of the operating system; the container builds it this way.
    /// </summary>
    public ConnectivityService()
      : this(new SystemNetworkState(), null)
    {
    }

    /// <summary>
    /// Creates the service over the network of the operating system and raises the event on the UI thread of
    /// <paramref name="dispatcher"/> when <c>NetworkChange</c> calls back elsewhere.
    /// </summary>
    /// <param name="dispatcher">Dispatcher of the head.</param>
    public ConnectivityService(IUiDispatcher dispatcher)
      : this(new SystemNetworkState(), dispatcher)
    {
    }

    internal ConnectivityService(INetworkState network)
      : this(network, null)
    {
    }

    internal ConnectivityService(INetworkState network, IUiDispatcher? dispatcher)
      : base(Read(network), dispatcher)
    {
        _network = network;
    }

    /// <inheritdoc />
    protected override void StartListening() => _network.Changed += OnNetworkChanged;

    /// <inheritdoc />
    protected override void StopListening() => _network.Changed -= OnNetworkChanged;

    private static bool Read(INetworkState network)
    {
        ArgumentNullException.ThrowIfNull(network);

        return network.IsAvailable;
    }

    private void OnNetworkChanged(object? sender, EventArgs e) => Update(_network.IsAvailable);
}
