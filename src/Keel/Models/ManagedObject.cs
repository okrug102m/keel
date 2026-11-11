using Keel.Abstractions;
using Keel.Services;

namespace Keel.Models;

/// <summary>
/// Base for everything the framework creates: exposes the scope it was created from and gives the
/// lifecycle callbacks empty defaults.
/// </summary>
public abstract class ManagedObject : BindableBase, IInternalManagedObject, IServiceProviderHost
{
    private IServiceProvider _services = EmptyServiceProvider.Instance;

    public IServiceProvider Services => _services;

    public virtual void OnCreated()
    {
    }

    public virtual void OnDestroy()
    {
    }

    void IServiceProviderHost.AttachServices(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);
        _services = provider;
    }
}
