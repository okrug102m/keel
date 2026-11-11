using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Wpf.Services;

/// <summary>
/// Template selector for view models that have no template in the resources: it asks
/// <see cref="IViewFactory"/>, so the convention and the fallback view work without registering anything.
/// </summary>
public sealed class WpfDataTemplateSelector : DataTemplateSelector
{
    private readonly IViewFactory _views;

    /// <summary>
    /// Creates the selector over the factory that resolves views.
    /// </summary>
    public WpfDataTemplateSelector(IViewFactory views)
    {
        ArgumentNullException.ThrowIfNull(views);

        _views = views;
    }

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        _ = container;

        if (item is null)
        {
            return null;
        }

        var viewType = _views.ResolveViewType(item.GetType());

        return viewType is null ? null : ViewTemplates.Create(viewType);
    }
}
