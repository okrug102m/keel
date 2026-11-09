using System;
using System.Windows;
using FragmentManager.Attributes;

namespace FragmentManager.Extensions
{
  public static class ApplicationDataTemplatesBuilderExt
  {
    /// <summary>
    /// Registers a <see cref="DataTemplate"/> for every discovered type marked with <see cref="ViewAttribute"/>.
    /// Calling it again only fills in missing templates.
    /// </summary>
    public static void UseDataTemplatesBuilderByAttributes(this ConfigurableApplication app)
    {
      if (app == null)
        throw new ArgumentNullException(nameof(app));

      if (app.AppContainer == null)
        throw new InvalidOperationException(
          "The service provider is not built yet. Call UseDataTemplatesBuilderByAttributes after the application has started.");

      foreach (var type in app.ViewModels)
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
  }
}
