using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services.Composition;

/// <summary>
/// Construction the compile-time registration calls into. The type is a <c>typeof</c> in generated code, so the
/// trimmer keeps its constructors and no warning is produced; the assembly scan goes through the same methods
/// under a local suppression.
/// </summary>
public static class RegistrationHelpers
{
    /// <summary>
    /// Builds a root window view model, attaches its services and runs its created hook, which is what the
    /// container registration of <see cref="Keel.Abstractions.Models.IWindowViewModel"/> needs.
    /// </summary>
    /// <param name="provider">Container that builds the view model.</param>
    /// <param name="type">Concrete root view model type.</param>
    /// <returns>The ready view model.</returns>
    public static object CreateWindowViewModel(
      IServiceProvider provider,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(type);

        var viewModel = (IWindowViewModel)TypeFactory.Instance.Create(type, provider);

        if (viewModel is IServiceProviderHost host)
        {
            host.AttachServices(provider);
        }

        var lifetime = provider.GetRequiredService<WindowViewModelLifetime>().Track(viewModel);
        lifetime.Created();

        return viewModel;
    }

    /// <summary>
    /// Builds a fragment through its constructor, so a fragment may take arguments that
    /// <c>CreateFragment</c> passes and <c>ValidateOnBuild</c> does not fail on it.
    /// </summary>
    /// <param name="provider">Container that builds the fragment.</param>
    /// <param name="type">Concrete fragment type.</param>
    /// <returns>The fragment.</returns>
    public static object CreateFragment(
      IServiceProvider provider,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type)
    {
        ArgumentNullException.ThrowIfNull(provider);
        ArgumentNullException.ThrowIfNull(type);

        return TypeFactory.Instance.Create(type, provider);
    }
}
