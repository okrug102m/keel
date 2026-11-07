using System;
using System.Linq;
using System.Windows;
using Autofac.Core;
using FragmentManager.Abstractions;
using FragmentManager.Attributes;

namespace FragmentManager.Extensions
{
  public static class ApplicationDataTemplatesBuilderExt
  {
    /// <summary>
    /// Registers a <see cref="DataTemplate"/> for every registered view model or fragment marked
    /// with <see cref="ViewAttribute"/>. Calling it again only fills in missing templates.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app)
    {
      if (app == null)
        throw new ArgumentNullException(nameof(app));

      var container = app.AppContainer
        ?? throw new InvalidOperationException(
          "The container is not built yet. Call UseDataTemplatesBuilderByAttributes after the application has started.");

      var types = container.ComponentRegistry.Registrations
        .SelectMany(registration => registration.Services)
        .OfType<IServiceWithType>()
        .Select(service => service.ServiceType)
        .Where(IsRenderable)
        .Distinct();

      foreach (var type in types)
      {
        var viewAttribute = (ViewAttribute?)Attribute.GetCustomAttribute(type, typeof(ViewAttribute));
        if (viewAttribute == null)
          continue;

        var key = new DataTemplateKey(type);
        if (app.Resources.Contains(key))
          continue;

        app.Resources[key] = new DataTemplate(type)
        {
          VisualTree = new FrameworkElementFactory(viewAttribute.ViewType)
        };
      }
    }

    private static bool IsRenderable(Type type)
    {
      if (type.IsAbstract)
        return false;

      return typeof(IViewModel).IsAssignableFrom(type) || typeof(IFragment).IsAssignableFrom(type);
    }
  }
}
