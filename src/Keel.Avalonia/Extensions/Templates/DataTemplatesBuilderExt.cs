using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions.Templates;

public static class DataTemplatesBuilderExt
{
    /// <summary>
    /// Registers the data templates: one for every generated <c>[View]</c> pair and, at the end, the selector
    /// that renders every other view model through <see cref="IViewFactory"/> — the table and the fallback view
    /// work without touching XAML.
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
        var table = app.AppContainer.GetService<IViewTable>();

        if (table is not null)
        {
            foreach (var type in app.ViewModels)
            {
                if (!table.TryResolve(type, out var viewType)
                  || app.DataTemplates.OfType<ViewDataTemplate>().Any(template => template.ViewModelType == type))
                {
                    continue;
                }

                app.DataTemplates.Add(new ViewDataTemplate(views, type, viewType));
            }
        }

        if (!app.DataTemplates.OfType<ViewModelTemplateSelector>().Any())
        {
            app.DataTemplates.Add(new ViewModelTemplateSelector(views));
        }
    }

    /// <summary>
    /// Name kept for applications written before the view factory existed.
    /// </summary>
    [Obsolete("Use UseKeelDataTemplates; this alias is removed in v6.")]
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app) => app.UseKeelDataTemplates();
}
