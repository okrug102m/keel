using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel;

/// <summary>
/// Renders a cached fragment by its type: <c>&lt;keel:KeelContent Data="{x:Type vm:ChartViewModel}" /&gt;</c>.
/// The fragment comes from the <see cref="IFragmentService"/> of the scope that owns the nearest view
/// model, and the view comes from the <c>[View]</c> data template.
/// </summary>
public class KeelContent : ContentControl
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
      nameof(Data),
      typeof(Type),
      typeof(KeelContent),
      new PropertyMetadata(null, OnDataChanged));

    public KeelContent()
    {
        Loaded += (_, _) => UpdateContent();
        DataContextChanged += (_, _) => UpdateContent();
    }

    /// <summary>Fragment type to render, usually written as <c>{x:Type vm:ChartViewModel}</c>.</summary>
    public Type? Data
    {
        get => (Type?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    private static void OnDataChanged(DependencyObject obj, DependencyPropertyChangedEventArgs args)
    {
        ((KeelContent)obj).UpdateContent();
    }

    private void UpdateContent()
    {
        var services = FindServices();

        Content = Data is { } fragmentType && services != null
          ? services.GetRequiredService<IFragmentService>().GetOrCreate(fragmentType)
          : null;
    }

    private IServiceProvider? FindServices()
    {
        DependencyObject? current = this;

        while (current != null)
        {
            if (current is FrameworkElement { DataContext: IInternalManagedObject managed })
            {
                return managed.Services;
            }

            current = LogicalTreeHelper.GetParent(current)
              ?? (current is Visual or Visual3D ? VisualTreeHelper.GetParent(current) : null);
        }

        return null;
    }
}
