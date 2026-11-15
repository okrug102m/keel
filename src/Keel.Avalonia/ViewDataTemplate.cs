using System.Globalization;
using System.Text;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Keel.Abstractions;

namespace Keel;

/// <summary>
/// Data template that renders <see cref="ViewModelType"/> with <see cref="ViewType"/>. The mapping
/// comes from the <see cref="Attributes.ViewAttribute"/>, not from naming conventions.
/// </summary>
/// <remarks>
/// The view is created by <see cref="IViewFactory"/>, so it can take services from the container exactly like
/// a view found by the naming convention.
/// </remarks>
public sealed class ViewDataTemplate : IDataTemplate
{
    private static readonly CompositeFormat NotAControl = CompositeFormat.Parse("'{0}' is not an Avalonia control.");

    private readonly IViewFactory _views;

    public ViewDataTemplate(IViewFactory views, Type viewModelType, Type viewType)
    {
        _views = views ?? throw new ArgumentNullException(nameof(views));
        ViewModelType = viewModelType ?? throw new ArgumentNullException(nameof(viewModelType));
        ViewType = viewType ?? throw new ArgumentNullException(nameof(viewType));

        if (!typeof(Control).IsAssignableFrom(viewType))
        {
            throw new ArgumentException(
              string.Format(CultureInfo.InvariantCulture, NotAControl, viewType),
              nameof(viewType));
        }
    }

    public Type ViewModelType { get; }

    public Type ViewType { get; }

    public bool Match(object? data) => data is not null && ViewModelType.IsInstanceOfType(data);

    public Control? Build(object? param)
    {
        return param is null ? null : _views.Create(param) as Control;
    }
}
