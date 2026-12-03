using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Composition;

/// <summary>
/// Base of the tables that ask several sources. The sources are asked in reverse registration order, so the
/// last registered table wins exactly as it did when the container answered a single descriptor.
/// </summary>
internal abstract class CompositeTable<TSource>
  where TSource : class
{
    private readonly object _gate = new();
    private readonly Func<TSource>[] _sources;
    private readonly TSource?[] _resolved;

    protected CompositeTable(IServiceProvider provider, IReadOnlyList<ServiceDescriptor> sources)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(sources);

        _sources = sources
          .Select(descriptor => (Func<TSource>)(() => Resolve(provider, descriptor)))
          .ToArray();
        _resolved = new TSource?[_sources.Length];
    }

    protected IEnumerable<TSource> Sources
    {
        get
        {
            for (var index = _sources.Length - 1; index >= 0; index--)
            {
                var value = _resolved[index];

                if (value is null)
                {
                    lock (_gate)
                    {
                        value = _resolved[index] ??= _sources[index]();
                    }
                }

                yield return value!;
            }
        }
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2067",
      Justification = "A table registered by type is rooted by the application registration; generated tables are rooted by their typeof.")]
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2072",
      Justification = "A table registered by type is rooted by the application registration; generated tables are rooted by their typeof.")]
    private static TSource Resolve(IServiceProvider provider, ServiceDescriptor descriptor)
    {
        if (descriptor.ImplementationInstance is TSource instance)
        {
            return instance;
        }

        if (descriptor.ImplementationFactory is not null)
        {
            return (TSource)descriptor.ImplementationFactory(provider);
        }

        return (TSource)ActivatorUtilities.CreateInstance(provider, descriptor.ImplementationType!);
    }
}

internal sealed class CompositeViewTable : CompositeTable<IViewTable>, IViewTable
{
    public CompositeViewTable(IServiceProvider provider, IReadOnlyList<ServiceDescriptor> sources)
      : base(provider, sources)
    {
    }

    public bool TryResolve(
      Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        foreach (var table in Sources)
        {
            if (table.TryResolve(viewModelType, out viewType))
            {
                return true;
            }
        }

        viewType = null!;

        return false;
    }
}

internal sealed class CompositeKeyedViewTable : CompositeTable<IKeyedViewTable>, IKeyedViewTable
{
    public CompositeKeyedViewTable(IServiceProvider provider, IReadOnlyList<ServiceDescriptor> sources)
      : base(provider, sources)
    {
    }

    public IReadOnlyCollection<string> Keys => Sources
      .SelectMany(table => table.Keys)
      .Distinct(StringComparer.Ordinal)
      .ToArray();

    public bool TryResolve(
      string key,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
    {
        foreach (var table in Sources)
        {
            if (table.TryResolve(key, out viewModelType, out viewType))
            {
                return true;
            }
        }

        viewModelType = null!;
        viewType = null!;

        return false;
    }
}

internal sealed class CompositeRouteTable : CompositeTable<IRouteTable>, IRouteTable
{
    public CompositeRouteTable(IServiceProvider provider, IReadOnlyList<ServiceDescriptor> sources)
      : base(provider, sources)
    {
        Dictionary<string, string> owners = new(StringComparer.Ordinal);

        foreach (var table in Sources)
        {
            if (table is not IRouteTableNames names)
            {
                continue;
            }

            var owner = table.GetType().FullName ?? table.GetType().Name;

            foreach (var route in names.Routes)
            {
                if (owners.TryGetValue(route, out var other) && !string.Equals(other, owner, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                      $"KEEL075: Route '{route}' is declared by both '{other}' and '{owner}'. A route belongs to one source.");
                }

                owners[route] = owner;
            }
        }
    }

    public bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewModelType)
    {
        foreach (var table in Sources)
        {
            if (table.TryResolve(route, out viewModelType))
            {
                return true;
            }
        }

        viewModelType = null!;

        return false;
    }
}

internal sealed class CompositeDialogTable : CompositeTable<IDialogTable>, IDialogTable
{
    public CompositeDialogTable(IServiceProvider provider, IReadOnlyList<ServiceDescriptor> sources)
      : base(provider, sources)
    {
    }

    public bool TryResolve(
      string route,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type dialogType)
    {
        foreach (var table in Sources)
        {
            if (table.TryResolve(route, out dialogType))
            {
                return true;
            }
        }

        dialogType = null!;

        return false;
    }
}
