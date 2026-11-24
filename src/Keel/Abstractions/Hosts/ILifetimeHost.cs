namespace Keel.Abstractions.Hosts;

/// <summary>
/// Internal seam: the navigation service hands the screen its lifetime token, so the screen can cancel its
/// own background work when it is destroyed.
/// </summary>
internal interface ILifetimeHost
{
    void AttachLifetime(CancellationToken lifetime);
}
