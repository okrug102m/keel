using System.Net.NetworkInformation;


namespace Keel.Services.Connectivity;

/// <summary>
/// The source <see cref="ConnectivityService"/> reads: the answer of <see cref="NetworkInterface"/> and the
/// callback of <see cref="NetworkChange"/>.
/// </summary>
/// <remarks>
/// The seam exists so a test can drive the transitions: everything above it — the initial value, the
/// de-duplication of repeated answers, the subscription and its removal — is the real service.
/// </remarks>
internal interface INetworkState
{
    /// <summary>Whether any interface is up with an address that is not the loopback one.</summary>
    bool IsAvailable { get; }

    /// <summary>Raised when an address of an interface changed, which includes an interface coming up or down.</summary>
    event EventHandler? Changed;
}

/// <summary>
/// <see cref="INetworkState"/> over the operating system: <see cref="NetworkInterface.GetIsNetworkAvailable"/>
/// answers the question and <see cref="NetworkChange.NetworkAddressChanged"/> tells when to ask again.
/// </summary>
/// <remarks>
/// The address event is the one every system reports; <c>NetworkAvailabilityChanged</c> only fires on Windows.
/// It repeats itself for a single change, so the de-duplication in the service is what keeps one change one
/// event.
/// </remarks>
internal sealed class SystemNetworkState : INetworkState
{
    private bool _watching;
    private EventHandler? _changed;

    /// <inheritdoc />
    public bool IsAvailable => NetworkInterface.GetIsNetworkAvailable();

    /// <inheritdoc />
    public event EventHandler? Changed
    {
        add
        {
            if (!_watching)
            {
                NetworkChange.NetworkAddressChanged += OnAddressChanged;
                _watching = true;
            }

            _changed += value;
        }
        remove
        {
            _changed -= value;

            if (_changed is not null || !_watching)
            {
                return;
            }

            NetworkChange.NetworkAddressChanged -= OnAddressChanged;
            _watching = false;
        }
    }

    private void OnAddressChanged(object? sender, EventArgs e) => _changed?.Invoke(this, EventArgs.Empty);
}
