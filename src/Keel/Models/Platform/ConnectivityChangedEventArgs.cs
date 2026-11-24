

namespace Keel.Models.Platform;

/// <summary>
/// The state a platform reported through <see cref="Keel.Abstractions.Services.IConnectivityService.ConnectivityChanged"/>.
/// </summary>
public sealed class ConnectivityChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments of a change.</summary>
    /// <param name="isOnline">The state after the change.</param>
    public ConnectivityChangedEventArgs(bool isOnline) => IsOnline = isOnline;

    /// <summary>The state after the change.</summary>
    public bool IsOnline { get; }
}
