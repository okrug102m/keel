using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace Keel;

/// <summary>
/// Data template that renders <see cref="ViewModelType"/> with <see cref="ViewType"/>. The mapping
/// comes from the <see cref="Attributes.ViewAttribute"/>, not from naming conventions.
/// </summary>
public sealed class ViewDataTemplate : IDataTemplate
{
    private static readonly CompositeFormat NotAControl = CompositeFormat.Parse("'{0}' is not an Avalonia control.");

    public ViewDataTemplate(Type viewModelType, Type viewType)
    {
        ViewModelType = viewModelType ?? throw new ArgumentNullException(nameof(viewModelType));
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));
    }

    public Type ViewModelType { get; }

    public Type ViewType { get; }

    public bool Match(object? data) => data is not null && ViewModelType.IsInstanceOfType(data);

    public Control? Build(object? param)
    {
        if (Activator.CreateInstance(ViewType) is not Control control)
        {
            throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, NotAControl, ViewType));
        }

        control.DataContext = param;
        return control;
    }
}
