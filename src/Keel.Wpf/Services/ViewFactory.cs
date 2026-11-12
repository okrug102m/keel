using System.Diagnostics.CodeAnalysis;
using System.Windows;
using Keel.Abstractions;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// WPF <see cref="IViewFactory"/>: the view type comes from <see cref="ViewLocator"/> (<c>[View]</c> first,
/// then the <c>FooViewModel</c> → <c>FooView</c> convention); an unknown type gets
/// <see cref="FallbackView"/>.
/// </summary>
/// <remarks>
/// A view is created through <see cref="ActivatorUtilities"/>, so it can take services from the container;
/// a view without a usable constructor still gets its parameterless one.
/// </remarks>
public sealed class ViewFactory : IViewFactory
{
    private readonly IServiceProvider _services;

    /// <summary>
    /// Creates the factory over the container that supplies the constructor arguments of a view.
    /// </summary>
    public ViewFactory(IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);

        _services = services;
    }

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

        var view = viewType != null && ActivatorUtilities.CreateInstance(_services, viewType) is FrameworkElement created
          ? (object)created
          : new FallbackView(viewModel.GetType());

        if (view is FrameworkElement element)
        {
            element.DataContext = viewModel;
        }

        return view;
    }
}
