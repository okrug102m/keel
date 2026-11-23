using Keel.Abstractions;

using Keel.Models;

namespace Keel.Services;

/// <summary>
/// <see cref="INotificationService"/> of a platform without system notifications: the core. Every call is a
/// no-op and <see cref="IsSupported"/> is <c>false</c>, so an application that raises a notification still runs
/// and can ask whether showing it makes sense.
/// </summary>
public sealed class NoopNotificationService : INotificationService, IKeelDefault
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public event EventHandler<NotificationActivation>? Activated
    {
        add => _ = value;
        remove => _ = value;
    }

    /// <inheritdoc />
    public Task<bool> RequestPermissionAsync(CancellationToken cancellationToken = default) => Task.FromResult(false);

    /// <inheritdoc />
    public Task ShowAsync(NotificationMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAsync(string id, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(id);

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task CancelAllAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    /// <inheritdoc />
    public NotificationActivation? TakeActivation() => null;
}
