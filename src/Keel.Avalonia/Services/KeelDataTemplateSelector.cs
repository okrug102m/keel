using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Keel.Abstractions;

namespace Keel.Avalonia.Services;

/// <summary>
/// Avalonia data template for every view model: it asks <see cref="IViewFactory"/> for the view, so a type
/// without <c>[View]</c> still renders through the naming convention, and an unknown one gets the fallback
/// view instead of an empty spot. Add it last: it matches anything that looks like a view model.
/// </summary>
public sealed class KeelDataTemplateSelector : IDataTemplate
{
    private readonly IViewFactory _views;

    /// <summary>
    /// Creates the selector over <paramref name="views"/>.
    /// </summary>
    public KeelDataTemplateSelector(IViewFactory views)
    {
        ArgumentNullException.ThrowIfNull(views);

        _views = views;
    }

    /// <inheritdoc />
    public bool Match(object? data) => data is IViewModel or IFragment or IWindowViewModel;

    /// <inheritdoc />
    public Control? Build(object? param) => param == null ? null : _views.Create(param) as Control;
}
