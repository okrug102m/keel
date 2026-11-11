namespace Keel.Abstractions;

/// <summary>
/// Object created by the framework: it knows its scope and its lifecycle callbacks.
/// </summary>
public interface IInternalManagedObject
{
    /// <summary>
    /// Scope the object was created from. Scoped services — <see cref="IFragmentService"/>,
    /// <see cref="IMessengerService"/> and the application ones — live as long as this object does.
    /// </summary>
    IServiceProvider Services { get; }

    void OnCreated();

    void OnDestroy();
}
