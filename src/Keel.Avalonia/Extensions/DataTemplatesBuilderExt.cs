using System.Reflection;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Services;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

public static class DataTemplatesBuilderExt
{
    /// <summary>
    /// Registers the data templates: one per type marked with <see cref="ViewAttribute"/> and, at the end, the
    /// selector that renders every other view model through <see cref="IViewFactory"/> — the naming convention
    /// and the fallback view work without touching XAML.
    /// </summary>
    public static void UseKeelDataTemplates(this ConfigurableApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.AppContainer is null)
        {
            throw new InvalidOperationException(
              "The service provider is not built yet. Call UseKeelDataTemplates after base.OnFrameworkInitializationCompleted().");
        }

        // Both kinds of template create their views through the factory, so a view may take services.
        var views = app.AppContainer.GetService<IViewFactory>()
          ?? throw new InvalidOperationException(
            "No IViewFactory is registered. Call AddKeelAvalonia before UseKeelDataTemplates.");

        foreach (var type in app.ViewModels)
        {
            var viewAttribute = type.GetCustomAttribute<ViewAttribute>();
            if (viewAttribute is null
              || app.DataTemplates.OfType<ViewDataTemplate>().Any(template => template.ViewModelType == type))
            {
                continue;
            }

            app.DataTemplates.Add(new ViewDataTemplate(views, type, viewAttribute.ViewType));
        }

        if (!app.DataTemplates.OfType<ViewModelTemplateSelector>().Any())
        {
            app.DataTemplates.Add(new ViewModelTemplateSelector(views));
        }
    }

    /// <summary>
    /// Name kept for the applications written before the view factory existed; same as
    /// <see cref="UseKeelDataTemplates"/>.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app) => app.UseKeelDataTemplates();
}
