using System.Windows;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

public static class DataTemplatesBuilderExt
{
    /// <summary>
    /// Registers a data template for every view model found by the scan: the <c>[View]</c> type when present,
    /// otherwise the type the naming convention resolves, and <see cref="FallbackView"/> when neither finds one.
    /// Calling it again only fills in missing templates.
    /// </summary>
    public static void UseKeelDataTemplates(this ConfigurableApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.AppContainer == null)
        {
            throw new InvalidOperationException(
              "The service provider is not built yet. Call UseKeelDataTemplates after base.OnStartup().");
        }

        if (app.AppContainer.GetService<IViewFactory>() is not { } views)
        {
            return;
        }

        foreach (var viewModel in app.ViewModels)
        {
            var key = new DataTemplateKey(viewModel);

            if (app.Resources.Contains(key))
            {
                continue;
            }

            var viewType = views.ResolveViewType(viewModel) ?? typeof(FallbackView);

            app.Resources[key] = new ViewDataTemplate(viewModel, viewType);
        }
    }

    /// <summary>
    /// Name kept for the applications written before the view factory existed; same as
    /// <see cref="UseKeelDataTemplates"/>.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app) => app.UseKeelDataTemplates();
}
