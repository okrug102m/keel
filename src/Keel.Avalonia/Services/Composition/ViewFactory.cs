using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Composition;

/// <summary>
/// Avalonia <see cref="IViewFactory"/>: the view type comes from <see cref="IViewTable"/>, the table the
/// registration generator writes from <c>[View]</c> attributes; an unknown type gets <see cref="FallbackView"/>.
/// </summary>
/// <remarks>
/// A view is created through <see cref="ActivatorUtilities"/>, so it can take services from the container;
/// a view without a usable constructor still gets its parameterless one. The constructor that takes a provider
/// alone is kept for callers that only need the fallback view; a normal application resolves the table from
/// the container.
/// </remarks>
public sealed class ViewFactory : IViewFactory
{
    private readonly IServiceProvider _services;
    private readonly IViewTable _views;

    /// <summary>
    /// Creates the factory over the container that supplies the constructor arguments of a view and an empty
    /// table, so every model gets <see cref="FallbackView"/>.
    /// </summary>
    /// <param name="services">Container that supplies the constructor arguments of a view.</param>
    public ViewFactory(IServiceProvider services)
      : this(services, EmptyViewTable.Instance)
    {
    }

    /// <summary>
    /// Creates the factory over the container and the generated view table.
    /// </summary>
    /// <param name="services">Container that supplies the constructor arguments of a view.</param>
    /// <param name="views">Table written by the registration generator.</param>
    public ViewFactory(IServiceProvider services, IViewTable views)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(views);

        _services = services;
        _views = views;
    }

    /// <inheritdoc />
    public Type? ResolveViewType(Type viewModelType)
    {
        ArgumentNullException.ThrowIfNull(viewModelType);

        return _views.TryResolve(viewModelType, out var viewType) ? viewType : null;
    }

    /// <inheritdoc />
    [UnconditionalSuppressMessage(
      "Trimming",
      "IL2072",
      Justification = "The view types come from the generated table or the assembly scan, and both root their constructors.")]
    public object Create(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        var viewType = ResolveViewType(viewModel.GetType());

        var view = viewType is not null && ActivatorUtilities.CreateInstance(_services, viewType) is Control created
          ? created
          : new FallbackView(viewModel.GetType());

        view.DataContext = viewModel;

        return view;
    }

    private sealed class EmptyViewTable : IViewTable
    {
        public static readonly EmptyViewTable Instance = new();

        private EmptyViewTable()
        {
        }

        public bool TryResolve(
          Type viewModelType,
          [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] out Type viewType)
        {
            viewType = null!;

            return false;
        }
    }
}
