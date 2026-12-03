using System.Diagnostics.CodeAnalysis;

namespace Keel.Services.Composition;

/// <summary>Explicit pairs registered through <c>Bind</c> or <c>BindByName</c>, asked before generated tables.</summary>
internal sealed class NamedViewTable : IViewTable, IKeyedViewTable
{
    private readonly Dictionary<Type, Pair> _byType = [];
    private readonly Dictionary<string, Pair> _byKey = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    public IReadOnlyCollection<string> Keys
    {
        get
        {
            lock (_gate)
            {
                return _byKey.Keys.OrderBy(key => key, StringComparer.Ordinal).ToArray();
            }
        }
    }

    public void Add(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);
        ArgumentNullException.ThrowIfNull(viewType);

        lock (_gate)
        {
            if (_byType.TryGetValue(viewModelType, out var existing) && existing.View != viewType)
            {
                throw new InvalidOperationException(
                  $"The type '{viewModelType.FullName}' already has the view '{existing.View.FullName}'. A second pair needs Replace.");
            }

            _byType[viewModelType] = new Pair(viewModelType, viewType);
        }
    }

    public void Add(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewType)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(viewModelType);
        ArgumentNullException.ThrowIfNull(viewType);

        lock (_gate)
        {
            if (_byKey.TryGetValue(key, out var existing)
              && (existing.ViewModel != viewModelType || existing.View != viewType))
            {
                throw new InvalidOperationException(
                  $"The key '{key}' already names another pair. A second pair needs Replace.");
            }

            _byKey[key] = new Pair(viewModelType, viewType);
            Add(viewModelType, viewType);
        }
    }

    public bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        lock (_gate)
        {
            if (_byType.TryGetValue(viewModelType, out var pair))
            {
                viewType = pair.View;
                return true;
            }
        }

        viewType = null!;

        return false;
    }

    private sealed class Pair(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type viewModel,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type view)
    {
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        public Type ViewModel { get; } = viewModel;

        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        public Type View { get; } = view;
    }

    public bool TryResolve(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        lock (_gate)
        {
            if (_byKey.TryGetValue(key, out var pair))
            {
                viewModelType = pair.ViewModel;
                viewType = pair.View;

                return true;
            }
        }

        viewModelType = null!;
        viewType = null!;

        return false;
    }
}

/// <summary>The convention pair <c>XViewModel</c> -> <c>XView</c>, resolved by the generated name table.</summary>
internal sealed class ConventionViewTable : IViewTable
{
    private readonly INameViewResolver _names;
    private readonly Type _viewModelType;

    public ConventionViewTable(INameViewResolver names, Type viewModelType)
    {
        _names = names ?? throw new ArgumentNullException(nameof(names));
        _viewModelType = viewModelType ?? throw new ArgumentNullException(nameof(viewModelType));
    }

    public bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        if (viewModelType == _viewModelType && _names.TryResolve(viewModelType, out viewType))
        {
            return true;
        }

        viewType = null!;

        return false;
    }
}
