using Android.Content;
using Android.Net;
using Keel.Abstractions;
using Keel.Services;

namespace Keel.Android;

/// <summary>
/// <see cref="IConnectivityService"/> of Android: the default network of the system as
/// <see cref="ConnectivityManager"/> reports it, including the <c>NET_CAPABILITY_VALIDATED</c> flag.
/// </summary>
/// <remarks>
/// <para>
/// "Online" means the default network is validated: the system has checked that it really reaches the internet.
/// A Wi-Fi network that is connected but requires a sign-in, or a mobile network that lost its data connection,
/// is therefore offline — which is the difference between a link and a route the desktop implementation cannot
/// make.
/// </para>
/// <para>
/// The state is read once in the constructor, so it is correct before the first handler. Listening is
/// <see cref="ConnectivityManager.RegisterDefaultNetworkCallback"/>: the callback is registered when the first
/// handler is added and unregistered when the last one is removed, so no timer and no probe is involved.
/// A device with no connectivity service reports <see cref="IConnectivityService.IsSupported"/> = <c>false</c>.
/// </para>
/// <para>
/// The callback runs on a thread of the system, so a handler that touches the UI marshals through
/// <see cref="IUiDispatcher"/> itself, like with every other platform event of Keel.
/// </para>
/// </remarks>
public sealed class ConnectivityService : ConnectivityServiceBase
{
    private readonly ConnectivityManager? _manager;
    private Callback? _callback;

    /// <summary>
    /// Creates the service over the connectivity manager of the context; the activity passes itself in.
    /// </summary>
    /// <param name="context">Context that provides the system service.</param>
    public ConnectivityService(Context context)
      : base(Query(context))
    {
        ArgumentNullException.ThrowIfNull(context);

        _manager = context.GetSystemService(Context.ConnectivityService) as ConnectivityManager;
    }

    /// <inheritdoc />
    public override bool IsSupported => _manager is not null;

    /// <inheritdoc />
    protected override void StartListening()
    {
        if (_manager is null)
        {
            return;
        }

        var callback = new Callback(this);

        try
        {
            _manager.RegisterDefaultNetworkCallback(callback);
            _callback = callback;
        }
        catch (Exception)
        {
            // A manager that is shutting down or a device that refuses the callback: the last state stays.
        }
    }

    /// <inheritdoc />
    protected override void StopListening()
    {
        var callback = _callback;
        _callback = null;

        if (_manager is null || callback is null)
        {
            return;
        }

        try
        {
            _manager.UnregisterNetworkCallback(callback);
        }
        catch (Exception)
        {
            // Already unregistered by the system: nothing to do.
        }
    }

    private static bool Query(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.GetSystemService(Context.ConnectivityService) is ConnectivityManager manager
          && IsValidated(manager);
    }

    private static bool IsValidated(ConnectivityManager manager)
    {
        var network = manager.ActiveNetwork;

        if (network is null)
        {
            return false;
        }

        var capabilities = manager.GetNetworkCapabilities(network);

        return capabilities?.HasCapability(NetCapability.Validated) == true;
    }

    private void Refresh()
    {
        if (_manager is not null)
        {
            Update(IsValidated(_manager));
        }
    }

    private sealed class Callback(ConnectivityService owner) : NetworkCallback
    {
        public override void OnAvailable(Network network) => owner.Refresh();

        public override void OnLost(Network network) => owner.Refresh();

        public override void OnCapabilitiesChanged(Network network, NetworkCapabilities networkCapabilities) =>
          owner.Refresh();

        public override void OnUnavailable() => owner.Refresh();
    }
}
