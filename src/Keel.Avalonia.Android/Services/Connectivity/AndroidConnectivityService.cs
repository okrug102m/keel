using Android.Content;
using Android.Net;
using Keel.Abstractions.Services;

namespace Keel.Services.Connectivity;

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
/// <c>RegisterDefaultNetworkCallback</c>: the callback is registered when the first
/// handler is added and unregistered when the last one is removed, so no timer and no probe is involved.
/// A device with no connectivity service reports <see cref="IConnectivityService.IsSupported"/> = <c>false</c>.
/// </para>
/// <para>
/// The callback runs on a thread of the system; the class hands it to <see cref="IUiDispatcher"/> through the
/// base class, so a handler runs on the UI thread and may change the view model directly. A head without a UI
/// in the process sets <c>KeelOptions.RaisePortEventsOnUiThread = false</c> to keep the thread of the system.
/// </para>
/// </remarks>
public sealed class AndroidConnectivityService : ConnectivityServiceBase, IKeelDefault
{
    private readonly ConnectivityManager? _manager;
    private Callback? _callback;

    /// <summary>
    /// Creates the service over the connectivity manager of the context; the activity passes itself in.
    /// </summary>
    /// <param name="context">Context that provides the system service.</param>
    public AndroidConnectivityService(Context context)
      : this(context, null)
    {
    }

    /// <summary>
    /// Creates the service over the connectivity manager of the context and raises the event on the UI thread
    /// of <paramref name="dispatcher"/> when the system calls back elsewhere.
    /// </summary>
    /// <param name="context">Context that provides the system service.</param>
    /// <param name="dispatcher">Dispatcher of the head; <c>null</c> keeps the thread of the system.</param>
    public AndroidConnectivityService(Context context, IUiDispatcher? dispatcher)
      : base(Query(context), dispatcher)
    {
        ArgumentNullException.ThrowIfNull(context);

        _manager = context.GetSystemService(Context.AndroidConnectivityService) as ConnectivityManager;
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

        return context.GetSystemService(Context.AndroidConnectivityService) is ConnectivityManager manager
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

    private sealed class Callback(AndroidConnectivityService owner) : ConnectivityManager.NetworkCallback
    {
        public override void OnAvailable(Network network) => owner.Refresh();

        public override void OnLost(Network network) => owner.Refresh();

        public override void OnCapabilitiesChanged(Network network, NetworkCapabilities networkCapabilities) =>
          owner.Refresh();

        public override void OnUnavailable() => owner.Refresh();
    }
}
