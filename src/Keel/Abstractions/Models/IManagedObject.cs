namespace Keel.Abstractions.Models;

/// <summary>
/// Object created by the framework: it knows its scope and its lifecycle callbacks.
/// </summary>
public interface IManagedObject
{
    /// <summary>
    /// Scope the object was created from. Scoped services — <see cref="Keel.Abstractions.Models.ITypedFragments"/>,
    /// <see cref="Keel.Abstractions.Services.IMessengerService"/> and the application ones — live as long as this object does.
    /// </summary>
    IServiceProvider Services { get; }

    void OnCreated();

    void OnDestroy();
}
