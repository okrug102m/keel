using System.Windows;

namespace Keel.Views;

/// <summary>
/// Data template that renders <see cref="ViewModelType"/> with <see cref="ViewType"/>. XAML needs the view type
/// at compile time, so a template built from a factory is the only programmatic alternative WPF offers.
/// </summary>
public sealed class ViewDataTemplate : DataTemplate
{
    /// <summary>
    /// Creates the template that instantiates <paramref name="viewType"/> for <paramref name="viewModelType"/>.
    /// </summary>
    public ViewDataTemplate(Type viewModelType, Type viewType)
    {
        ViewModelType = viewModelType ?? throw new ArgumentNullException(nameof(viewModelType));
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));

#pragma warning disable CS0618 // FrameworkElementFactory is obsolete, but no live replacement exists for templates built at run time.
        DataType = viewModelType;
        VisualTree = new FrameworkElementFactory(viewType);
#pragma warning restore CS0618
    }

    /// <summary>
    /// View model this template is registered for.
    /// </summary>
    public Type ViewModelType { get; }

    /// <summary>
    /// View created for <see cref="ViewModelType"/>.
    /// </summary>
    public Type ViewType { get; }
}
