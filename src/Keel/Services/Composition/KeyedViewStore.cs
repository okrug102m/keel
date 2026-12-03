using System.Diagnostics.CodeAnalysis;

namespace Keel.Services.Composition;

/// <summary>
/// Keyed view models of one screen scope. <c>KeyContent</c> asks it for a pair declared with a key, so two
/// slots with the same key show one instance and the screen scope destroys it.
/// </summary>
internal interface IKeyedViewStore
{
    object GetOrCreate(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType);
}

internal sealed class KeyedViewStore : IKeyedViewStore, IDisposable
{
    private readonly IServiceProvider _provider;
    private readonly ITypeFactory _factory;
    private readonly Dictionary<string, object> _views = new(StringComparer.Ordinal);
    private readonly Dictionary<string, ObjectLifetime> _lifetimes = new(StringComparer.Ordinal);

    public KeyedViewStore(IServiceProvider provider, ITypeFactory factory)
    {
        _provider = provider;
        _factory = factory;
    }

    public object GetOrCreate(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType)
    {
        if (_views.TryGetValue(key, out var existing))
        {
            return existing;
        }

        var view = _factory.Create(viewModelType, _provider);
        var lifetime = new ObjectLifetime(view, _provider);
        lifetime.Created();

        _views.Add(key, view);
        _lifetimes.Add(key, lifetime);

        return view;
    }

    public void Dispose()
    {
        foreach (var lifetime in _lifetimes.Values)
        {
            lifetime.Dispose();
        }

        _lifetimes.Clear();
        _views.Clear();
    }
}
