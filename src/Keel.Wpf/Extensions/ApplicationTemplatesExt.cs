using System.Windows;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions;

public static class ApplicationTemplatesExt
{
    /// <summary>
    /// Registers a data template for every view model found by the scan: the <c>[View]</c> type when present,
    /// otherwise the type the naming convention resolves. The selector from the package covers the rest.
    /// </summary>
    public static void UseKeelDataTemplates(this ConfigurableApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.AppContainer == null)
        {
            throw new InvalidOperationException(
              "The service provider is not built yet. Call UseKeelDataTemplates after base.OnStartup().");
        }

        var views = app.AppContainer.GetService<IViewFactory>();

        if (views == null || Application.Current == null)
        {
            return;
        }

        foreach (var viewModel in app.ViewModels)
        {
            var key = new DataTemplateKey(viewModel);

            if (Application.Current.Resources.Contains(key) || views.ResolveViewType(viewModel) is not { } viewType)
            {
                continue;
            }

            Application.Current.Resources[key] = ViewTemplates.Create(viewType);
        }
    }
}
