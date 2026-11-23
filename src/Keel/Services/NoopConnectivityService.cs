using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IConnectivityService"/> of a platform that has no notion of a network, and the state of a head
/// that replaced nothing: <see cref="IsSupported"/> is <c>false</c> and nothing is raised.
/// </summary>
/// <remarks>
/// <see cref="IsOnline"/> answers <c>true</c>, not <c>false</c>: an application should not block what it could
/// do just because the platform cannot tell it that the network is there. <see cref="IsSupported"/> is what
/// separates "unknown" from "offline", so a screen that hides its content when offline checks it first.
/// </remarks>
public sealed class NoopConnectivityService : IConnectivityService, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsOnline => true;

    /// <inheritdoc />
    public event EventHandler<ConnectivityChangedEventArgs>? ConnectivityChanged
    {
        add => _ = value;
        remove => _ = value;
    }
}
