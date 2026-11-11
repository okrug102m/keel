using System.Diagnostics.CodeAnalysis;
using System.Windows;
using Keel.Abstractions;
using Keel.Services;
using Keel.Views;

namespace Keel.Wpf.Services;

/// <summary>
/// WPF <see cref="IViewFactory"/>: the view type comes from <see cref="ViewLocator"/> (<c>[View]</c> first,
/// then the <c>FooViewModel</c> → <c>FooView</c> convention); an unknown type gets
/// <see cref="WpfFallbackView"/>.
/// </summary>
public sealed class WpfViewFactory : IViewFactory
{
    /// <inheritdoc />
    public Type? ResolveViewType(Type viewModelType) => ViewLocator.Resolve(viewModelType);

    /// <inheritdoc />
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2072",
      Justification = "Views are the application's own types and are rooted by the XAML that declares them.")]
    public object Create(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var viewType = ResolveViewType(viewModel.GetType());

        var view = viewType != null && Activator.CreateInstance(viewType) is FrameworkElement created
          ? (object)created
          : new WpfFallbackView(viewModel.GetType());

        if (view is FrameworkElement element)
        {
            element.DataContext = viewModel;
        }

        return view;
    }
}
