using Avalonia;
using Avalonia.Controls;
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
    public static readonly StyledProperty<Type?> DataProperty =
      AvaloniaProperty.Register<KeelContent, Type?>(nameof(Data));

    /// <summary>Fragment type to render, usually written as <c>{x:Type vm:ChartViewModel}</c>.</summary>
    public Type? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DataProperty || change.Property == DataContextProperty)
        {
            UpdateContent();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        UpdateContent();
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
        StyledElement? current = this;

        while (current != null)
        {
            if (current.DataContext is IInternalManagedObject managed)
            {
                return managed.Services;
            }

            current = current.Parent;
        }

        return null;
    }
}
