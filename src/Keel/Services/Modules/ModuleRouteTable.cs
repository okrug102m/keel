using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Modules;

/// <summary>
/// Routes a module adds. A keyed screen keeps its pair in <see cref="IKeyedViewTable"/>; a typed screen stores
/// its view model type directly, so this table never copies a view model for a key.
/// </summary>
internal sealed class ModuleRouteTable : IRouteTable, IRouteTableNames
{
    private readonly Dictionary<string, RouteTarget> _routes = new(StringComparer.Ordinal);
    private readonly List<string> _fragmentKeys = [];
    private IKeyedViewTable? _keyed;

    public IReadOnlyCollection<string> Routes => _routes.Keys;

    public void AddRoute(string route, string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        SetRoute(route, new RouteTarget(key, null));
    }

    public void AddRoute(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        ArgumentNullException.ThrowIfNull(viewModelType);
        SetRoute(route, new RouteTarget(null, viewModelType));
    }

    public void RemoveRoute(string route)
    {
        _routes.Remove(route);
    }

    public void AddFragment(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (!_fragmentKeys.Contains(key, StringComparer.Ordinal))
        {
            _fragmentKeys.Add(key);
        }
    }

    /// <summary>Binds the keyed table once the container exists and validates every string reference.</summary>
    public ModuleRouteTable Bind(IServiceProvider provider)
    {
        ArgumentNullException.ThrowIfNull(provider);

        _keyed = provider.GetService<IKeyedViewTable>();

        if (_keyed is null && (_routes.Values.Any(target => target.Key is not null) || _fragmentKeys.Count > 0))
        {
            throw new InvalidOperationException(
              "A module refers to a keyed pair, but no IKeyedViewTable is registered. Add the generated registration or [View(Key = ...)].");
        }

        foreach (var (route, target) in _routes)
        {
            if (target.Key is { } key)
            {
                Validate(key, route, typeof(IViewModel));
            }
        }

        foreach (var key in _fragmentKeys)
        {
            Validate(key, null, typeof(IFragment));
        }

        return this;
    }

    public bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType)
    {
        viewModelType = null!;

        if (!_routes.TryGetValue(route, out var target))
        {
            return false;
        }

        if (target.Type is { } type)
        {
            viewModelType = type;

            return true;
        }

        return _keyed is not null
          && target.Key is { } key
          && _keyed.TryResolve(key, out viewModelType, out _)
          && typeof(IViewModel).IsAssignableFrom(viewModelType);
    }

    private void SetRoute(string route, RouteTarget target)
    {
        if (_routes.TryGetValue(route, out var owner) && !owner.Equals(target))
        {
            throw new InvalidOperationException(
              $"Route '{route}' is already registered by '{owner}' and cannot also point to '{target}'.");
        }

        _routes[route] = target;
    }

    private void Validate(string key, string? route, Type expected)
    {
        var table = _keyed!;

        if (!table.TryResolve(key, out var type, out _))
        {
            throw new InvalidOperationException(
              $"Module route '{route ?? key}' refers to key '{key}', which is not declared. Known keys: {string.Join(", ", table.Keys)}.");
        }

        if (!expected.IsAssignableFrom(type))
        {
            throw new InvalidOperationException(
              $"Module route '{route ?? key}' refers to key '{key}', which is {type.FullName}, not {expected.Name}.");
        }
    }

    private sealed record RouteTarget(string? Key, Type? Type)
    {
        public override string ToString() => Key ?? Type?.FullName ?? "unknown";
    }
}
