using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="IBackgroundSession"/> of a platform that cannot keep a process alive: the core, the desktop and
/// the web. <see cref="IsSupported"/> is <c>false</c>, a start reports <c>false</c> and nothing below throws.
/// </summary>
/// <remarks>
/// A desktop window and a browser tab have no lifetime of their own to protect: closing them ends the work,
/// and the system does not sleep a visible process. The no-op keeps the same screen working on every head, so
/// the application does not branch on the platform.
/// </remarks>
public sealed class NoopBackgroundSession : IBackgroundSession, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsRunning => false;

    /// <inheritdoc />
    public event EventHandler<BackgroundSessionStoppedEventArgs>? Stopped
    {
        add => _ = value;
        remove => _ = value;
    }

    /// <inheritdoc />
    public Task<bool> StartAsync(
      BackgroundSessionRequest request,
      CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        return Task.FromResult(false);
    }

    /// <inheritdoc />
    public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
