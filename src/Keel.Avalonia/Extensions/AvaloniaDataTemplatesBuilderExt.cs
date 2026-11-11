using System.Reflection;
using Keel.Attributes;

namespace Keel.Extensions;

public static class AvaloniaDataTemplatesBuilderExt
{
    /// <summary>
    /// Registers a data template for every discovered type marked with <see cref="ViewAttribute"/>.
    /// Calling it again only adds missing templates.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        if (app.AppContainer == null)
        {
            throw new InvalidOperationException(
              "The service provider is not built yet. Call UseDataTemplatesBuilderByAttributes after base.OnFrameworkInitializationCompleted().");
        }

        foreach (var type in app.ViewModels)
        {
            var viewAttribute = type.GetCustomAttribute<ViewAttribute>();
            if (viewAttribute == null)
            {
                continue;
            }

            if (app.DataTemplates.OfType<ViewDataTemplate>().Any(template => template.ViewModelType == type))
            {
                continue;
            }

            app.DataTemplates.Add(new ViewDataTemplate(type, viewAttribute.ViewType));
        }
    }
}
