

namespace Keel.Abstractions.Services;

/// <summary>
/// Whether the application can reach the network, as the platform sees it: a state with an event, instead of a
/// guess from a socket that has not noticed the Wi-Fi is gone or from the error of the last request.
/// </summary>
/// <remarks>
/// <para>
/// <see cref="IsOnline"/> is a snapshot: a screen reads it once when it is built and follows
/// <see cref="ConnectivityChanged"/> after that. The event comes from the subscription of the platform — the
/// framework does not poll on a timer — and a platform that reports the same state twice does not raise it
/// twice.
/// </para>
/// <para>
/// The core alone registers <c>NoopConnectivityService</c>, which reports <see cref="IsSupported"/> =
/// <c>false</c>: that is the answer of a platform with no notion of a network. The desktop package replaces it
/// with the implementation over <c>NetworkChange</c> and <c>NetworkInterface</c>; the Android and web packages
/// replace it with their own. A head that keeps a different source of the truth registers its own service.
/// </para>
/// </remarks>
public interface IConnectivityService
{
    /// <summary>
    /// Whether <see cref="IsOnline"/> means anything on this platform; <c>false</c> leaves the property and the
    /// event with nothing behind them, and a screen keeps working as if the network were there.
    /// </summary>
    bool IsSupported { get; }

    /// <summary>
    /// The state the platform reported last: <c>true</c> when the application is expected to reach the network.
    /// </summary>
    bool IsOnline { get; }

    /// <summary>
    /// Raised after the state really changed, once per change, on the UI thread: when the platform calls back on
    /// another thread, the implementation marshals the event through <see cref="Keel.Abstractions.Services.IUiDispatcher"/> unless
    /// <see cref="Keel.Runtime.KeelRuntime.RaisePortEventsOnUiThread"/> is <c>false</c>.
    /// </summary>
    event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged;
}
