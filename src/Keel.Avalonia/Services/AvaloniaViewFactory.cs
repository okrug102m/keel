using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Services;
using Keel.Views;

namespace Keel.Avalonia.Services;

/// <summary>
/// Avalonia <see cref="IViewFactory"/>: the view type comes from <see cref="ViewLocator"/>
/// (<c>[View]</c> first, then the <c>FooViewModel</c> → <c>FooView</c> convention) and is created once per
/// call; an unknown type gets <see cref="FallbackView"/>.
/// </summary>
public sealed class AvaloniaViewFactory : IViewFactory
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

        var view = viewType != null && Activator.CreateInstance(viewType) is Control created
          ? created
          : new FallbackView(viewModel.GetType());

        view.DataContext = viewModel;

        return view;
    }
}
