
namespace Keel.Services.Navigation;

/// <summary>Filters registered globally, by module group and for a single screen.</summary>
internal sealed class ScreenFilterRegistry
{
    private readonly List<Type> _global = [];
    private readonly Dictionary<string, List<Type>> _byPrefix = new(StringComparer.Ordinal);
    private readonly Dictionary<Type, List<Type>> _byType = [];

    public void AddGlobal(Type filter)
    {
        if (!_global.Contains(filter))
        {
            _global.Add(filter);
        }
    }

    public void AddGroup(string prefix, Type filter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        ArgumentNullException.ThrowIfNull(filter);

        if (!_byPrefix.TryGetValue(prefix, out var filters))
        {
            filters = [];
            _byPrefix[prefix] = filters;
        }

        if (!filters.Contains(filter))
        {
            filters.Add(filter);
        }
    }

    public void AddScreen(Type viewModelType, string route, Type filter)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ArgumentNullException.ThrowIfNull(filter);

        if (!_byType.TryGetValue(viewModelType, out var filters))
        {
            filters = [];
            _byType[viewModelType] = filters;
        }

        if (!filters.Contains(filter))
        {
            filters.Add(filter);
        }

        if (!string.IsNullOrWhiteSpace(route))
        {
            AddGroup(route, filter);
        }
    }

    public IReadOnlyList<Type> For(Type viewModelType, string? route)
    {
        List<Type> filters = [.. _global];

        if (route is not null)
        {
            foreach (var pair in _byPrefix)
            {
                if (route.StartsWith(pair.Key, StringComparison.Ordinal)
                  && (route.Length == pair.Key.Length || route[pair.Key.Length] == '/'))
                {
                    foreach (var filter in pair.Value)
                    {
                        if (!filters.Contains(filter))
                        {
                            filters.Add(filter);
                        }
                    }
                }
            }
        }

        if (_byType.TryGetValue(viewModelType, out var screenFilters))
        {
            foreach (var filter in screenFilters)
            {
                if (!filters.Contains(filter))
                {
                    filters.Add(filter);
                }
            }
        }

        return filters;
    }
}
