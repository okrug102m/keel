using Keel.Abstractions;
using Keel.Extensions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Keel.Testing;

/// <summary>
/// Composition for a view model test: the framework services with a dispatcher the test drains itself.
/// </summary>
/// <remarks>
/// The default dispatcher is <see cref="RecordingUiDispatcher"/>, so nothing has to pretend to be on a UI
/// thread. A view model test therefore needs no window system at all and runs on any operating system.
/// </remarks>
public static class TestServices
{
    /// <summary>
    /// Creates the collection: the framework services and the recording dispatcher, then
    /// <paramref name="configure"/> for the test's own registrations.
    /// </summary>
    /// <param name="configure">Registrations of the test; they run last, so they win.</param>
    /// <returns>The collection, ready for <c>BuildServiceProvider</c>.</returns>
    /// <remarks>
    /// The types of the test assembly are not scanned: a test names what it uses, which keeps the provider
    /// deterministic and lets <c>ValidateOnBuild</c> catch a missing dependency. Pass assemblies to
    /// <c>AddKeel</c> inside <paramref name="configure"/> when a test really wants the scan.
    /// </remarks>
    public static IServiceCollection Create(Action<IServiceCollection>? configure = null)
    {
        var services = new ServiceCollection();

        services.AddKeel(NoRegistration.Instance);
        services.Replace(ServiceDescriptor.Singleton<RecordingUiDispatcher, RecordingUiDispatcher>());
        services.Replace(
          ServiceDescriptor.Singleton<IUiDispatcher>(provider => provider.GetRequiredService<RecordingUiDispatcher>()));

        configure?.Invoke(services);

        return services;
    }

    /// <summary>
    /// Builds a provider over <see cref="Create"/> with <c>ValidateOnBuild</c>, so a missing dependency fails
    /// in the test instead of at the first navigation.
    /// </summary>
    /// <param name="configure">Registrations of the test.</param>
    /// <returns>The provider; the test disposes it.</returns>
    public static ServiceProvider Build(Action<IServiceCollection>? configure = null)
    {
        return Create(configure).BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
    }

    /// <summary>
    /// Registration that names no types: the framework services without an assembly scan.
    /// </summary>
    private sealed class NoRegistration : IKeelRegistration
    {
        public static NoRegistration Instance { get; } = new();

        public IReadOnlyList<Type> Register(IServiceCollection services) => [];
    }
}
