using System.Windows;

namespace Keel.Views;

/// <summary>
/// Builds a data template for a view type that is only known at run time. XAML templates need the type at
/// compile time, and a template built from a factory is the only programmatic alternative WPF offers.
/// </summary>
public static class ViewTemplates
{
    /// <summary>
    /// Creates the template that instantiates <paramref name="viewType"/>.
    /// </summary>
    public static DataTemplate Create(Type viewType)
    {
        ArgumentNullException.ThrowIfNull(viewType);

#pragma warning disable CS0618 // FrameworkElementFactory is obsolete, but no live replacement exists for templates built at run time.
        var factory = new FrameworkElementFactory(viewType);

        return new DataTemplate { VisualTree = factory, DataType = viewType };
#pragma warning restore CS0618
    }
}
