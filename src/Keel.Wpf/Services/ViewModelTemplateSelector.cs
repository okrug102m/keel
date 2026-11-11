using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Services;

/// <summary>
/// Template selector for a spot that is not covered by the templates from
/// <see cref="Extensions.DataTemplatesBuilderExt.UseKeelDataTemplates"/>: it asks <see cref="IViewFactory"/>,
/// so the convention and the fallback view work there too. Assign it to <c>ContentTemplateSelector</c>.
/// </summary>
public sealed class ViewModelTemplateSelector : DataTemplateSelector
{
    private readonly IViewFactory _views;

    /// <summary>
    /// Creates the selector over the factory that resolves views.
    /// </summary>
    public ViewModelTemplateSelector(IViewFactory views)
    {
        ArgumentNullException.ThrowIfNull(views);

        _views = views;
    }

    /// <inheritdoc />
    public override DataTemplate? SelectTemplate(object? item, DependencyObject container)
    {
        _ = container;

        return item is null
          ? null
          : new ViewDataTemplate(item.GetType(), _views.ResolveViewType(item.GetType()) ?? typeof(FallbackView));
    }
}
