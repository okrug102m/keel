using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;


namespace Keel.Services.Composition;

/// <summary>
/// Legacy reflection mapping from a view model type to a view type, kept for source compatibility.
/// </summary>
/// <remarks>
/// The application path no longer calls this type: <c>ViewFactory</c> reads the table the registration generator
/// writes from <c>[View]</c> attributes (<c>IViewTable</c>), and an unknown type gets <c>FallbackView</c>.
/// </remarks>
[Obsolete("Use IViewTable; this reflective helper will be removed in v6.")]
public static class ViewLocator
{
    private const string ViewModelSuffix = "ViewModel";

    private const string ViewsSegment = ".ViewModels";

    // One lookup per model type: the attribute, the reflection and the type assembly are read once, then the cache answers.
    private static readonly ConcurrentDictionary<Type, Type?> Cache = new();

    /// <summary>
    /// Resolves the view type: <see cref="Keel.Attributes.ViewAttribute"/> wins, then the <c>FooViewModel</c> → <c>FooView</c>
    /// convention in the matching <c>.Views</c> namespace, then the same convention in the view model's own
    /// namespace.
    /// </summary>
    /// <returns>The view type or <c>null</c> when neither the attribute nor the convention finds one.</returns>
    public static Type? Resolve(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        return Cache.GetOrAdd(viewModelType, ResolveCore);
    }

    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2070",
      Justification = "The view types are part of the application and are rooted by the views that use them.")]
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2026",
      Justification = "Views are resolved from the application's own assembly by name; the views are rooted by the XAML that uses them.")]
    private static Type? ResolveCore(Type viewModelType)
    {
        var attribute = viewModelType.GetCustomAttribute<ViewAttribute>();
        if (attribute is not null)
        {
            return attribute.ViewType;
        }

        var name = viewModelType.Name;
        var viewName = name.EndsWith(ViewModelSuffix, StringComparison.Ordinal)
          ? string.Concat(name.AsSpan(0, name.Length - ViewModelSuffix.Length), "View")
          : name + "View";

        var assembly = viewModelType.Assembly;
        var @namespace = viewModelType.Namespace;

        if (@namespace is not null && @namespace.Contains(ViewsSegment, StringComparison.Ordinal))
        {
            var viewsNamespace = @namespace.Replace(ViewsSegment, ".Views", StringComparison.Ordinal);
            var conventional = assembly.GetType(viewsNamespace + "." + viewName, throwOnError: false);

            if (conventional is not null)
            {
                return conventional;
            }
        }

        return assembly.GetType((@namespace is null ? string.Empty : @namespace + ".") + viewName, throwOnError: false);
    }
}
