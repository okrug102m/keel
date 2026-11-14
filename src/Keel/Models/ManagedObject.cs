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
    private IDisposable? _messages;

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

        _messages?.Dispose();
        _messages = null;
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
        AttachMessages(provider);
    }

    /// <summary>
    /// Подписывает обработчики <c>[MessageHandler]</c>, если тип их объявил: каналы приходят из того же
    /// scope, что и остальные зависимости, и освобождаются в <see cref="OnDestroy"/>.
    /// </summary>
    private void AttachMessages(IServiceProvider provider)
    {
        if (_messages is not null || this is not IMessageHandlerHost host)
        {
            return;
        }

        var screen = provider.GetService(typeof(IMessengerService)) as IMessengerService;
        var application = provider.GetService(typeof(IApplicationMessenger)) as IApplicationMessenger;

        if (screen is not null || application is not null)
        {
            _messages = host.AttachMessages(screen, application);
        }
    }
}
