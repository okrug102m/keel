using Keel.Abstractions;

namespace Keel.Models;

/// <summary>
/// Base for everything the framework creates: exposes the scope it was created from and gives the
/// lifecycle callbacks empty defaults.
/// </summary>
public abstract class ManagedObject : BindableBase, IManagedObject, IServiceProviderHost, ILifetimeHost
{
    private IServiceProvider _services = NullServices.Instance;
    private CancellationToken _lifetime = CancellationToken.None;
    private IDisposable? _messages;

    /// <summary>
    /// Scope the object was created from, for the views that resolve a service from markup. New code should take
    /// its dependencies through the constructor; this remains for the view models a data template creates.
    /// </summary>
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

        // An early seam: the object was created by the container, so the nested [DependsOn]
        // sources can be hooked up before the view reads anything.
        EnsureDependentSources();
        AttachMessages(provider);
    }

    /// <summary>
    /// Subscribes the <c>[MessageHandler]</c> handlers when the type declared any: the channels come from the
    /// same scope as the other dependencies and are released in <see cref="OnDestroy"/>.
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

    /// <summary>
    /// Scope of an object built outside the container: it resolves nothing.
    /// </summary>
    private sealed class NullServices : IServiceProvider
    {
        public static readonly NullServices Instance = new();

        private NullServices()
        {
        }

        public object? GetService(Type serviceType) => null;
    }
}
