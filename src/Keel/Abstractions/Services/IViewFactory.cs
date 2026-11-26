namespace Keel.Abstractions.Services;

/// <summary>
/// Turns a view model into its view. The platform package implements it: the mapping comes from the table the
/// registration generator writes from <see cref="Attributes.ViewAttribute"/>, then from a fallback view that
/// tells which type has no view.
/// </summary>
public interface IViewFactory
{
    /// <summary>
    /// Resolves the view type for <paramref name="viewModelType"/> without creating it; <c>null</c> when the
    /// table has no pair and the caller should use the fallback.
    /// </summary>
    Type? ResolveViewType(Type viewModelType);

    /// <summary>
    /// Creates the view for <paramref name="viewModel"/> and assigns it as the data context. Never throws for
    /// a missing view: an unknown type gets the fallback view.
    /// </summary>
    object Create(object viewModel);
}
