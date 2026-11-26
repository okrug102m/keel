namespace Keel.Abstractions.Services;

/// <summary>
/// Marks the object that draws the overlays of an application: the platform control that holds the layers, for
/// example <c>OverlayHost</c>.
/// </summary>
/// <remarks>
/// The marker has no members. The core needs the host only to hand it to <see cref="IOverlayService"/> and to
/// ask which layer that host must close, so the service never inspects a platform object and the platform keeps
/// its own type: <c>object? host</c> stays for the implementations that were written before this marker.
/// </remarks>
public interface IOverlayHost
{
}
