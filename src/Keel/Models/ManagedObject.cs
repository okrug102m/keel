using Keel.Abstractions;
using Keel.Services;

namespace Keel.Models;

/// <summary>
/// Base for everything the framework creates: exposes the scope it was created from and gives the
/// lifecycle callbacks empty defaults.
/// </summary>
public abstract class ManagedObject : BindableBase, IInternalManagedObject, IServiceProviderHost, ILifetimeHost
{
    private IServiceProvider _services = EmptyServiceProvider.Instance;
    private CancellationToken _lifetime = CancellationToken.None;

    public IServiceProvider Services => _services;

    /// <summary>
    /// Cancelled when the screen is destroyed, so background work started by the screen can stop with it.
    /// </summary>
    public CancellationToken LifetimeToken => _lifetime;

    public virtual void OnCreated()
    {
    }

    public virtual void OnDestroy()
    {
        ReleaseDependentSources();
    }

    /// <inheritdoc />
    public virtual Task OnCreatedAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public virtual Task OnPauseAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    /// <inheritdoc />
    public virtual Task OnDestroyAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    void ILifetimeHost.AttachLifetime(CancellationToken lifetime) => _lifetime = lifetime;

    void IServiceProviderHost.AttachServices(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _services = provider;

        // Ранний шов: объект создан контейнером, значит можно подписаться на вложенные источники
        // [DependsOn] до первого обращения вьюхи.
        EnsureDependentSources();
    }
}
