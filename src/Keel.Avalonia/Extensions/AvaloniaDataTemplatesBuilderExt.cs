using System.Reflection;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Avalonia.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

public static class AvaloniaDataTemplatesBuilderExt
{
    /// <summary>
    /// Registers the data templates: one per type marked with <see cref="ViewAttribute"/> and, at the end, the
    /// selector that renders every other view model through <see cref="IViewFactory"/> — the naming convention
    /// and the fallback view work without touching XAML.
    /// </summary>
    public static void UseKeelDataTemplates(this ConfigurableApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.AppContainer == null)
        {
            throw new InvalidOperationException(
              "The service provider is not built yet. Call UseKeelDataTemplates after base.OnFrameworkInitializationCompleted().");
        }

        foreach (var type in app.ViewModels)
        {
            var viewAttribute = type.GetCustomAttribute<ViewAttribute>();
            if (viewAttribute == null
              || app.DataTemplates.OfType<ViewDataTemplate>().Any(template => template.ViewModelType == type))
            {
                continue;
            }

            app.DataTemplates.Add(new ViewDataTemplate(type, viewAttribute.ViewType));
        }

        if (app.AppContainer.GetService<IViewFactory>() is { } views
          && !app.DataTemplates.OfType<KeelDataTemplateSelector>().Any())
        {
            app.DataTemplates.Add(new KeelDataTemplateSelector(views));
        }
    }

    /// <summary>
    /// Name kept for the applications written before the view factory existed; same as
    /// <see cref="UseKeelDataTemplates"/>.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app) => app.UseKeelDataTemplates();
}
