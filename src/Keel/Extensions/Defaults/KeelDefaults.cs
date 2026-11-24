using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Extensions.Defaults;

/// <summary>
/// The registration policy of every Keel head: a head replaces the defaults of Keel and never a registration of
/// the application.
/// </summary>
/// <remarks>
/// <para>
/// The rule is the same for every port and does not depend on the order of the calls. A registration the
/// application made before <c>AddKeel*</c> stays, because the head sees it and adds nothing; one made after is
/// the last descriptor of the service type, so the container answers through it. An application that registers
/// the same port twice is governed by the ordinary rules of
/// <see cref="Microsoft.Extensions.DependencyInjection.IServiceCollection"/>: the last registration wins.
/// </para>
/// <para>
/// A default names its layer: the core adds one only when the port is absent, the desktop head replaces the
/// core, and a platform head replaces both. A platform default is therefore not undone when the desktop head is
/// registered after it, which is the order of <c>ConfigurableApplication</c>, where <c>ConfigureServices</c> runs
/// before the framework builds the container.
/// </para>
/// <para>
/// A head registers its own implementation through <see cref="ReplaceKeelDefault(IServiceCollection, ServiceDescriptor)"/>, which tags the descriptor
/// as a default of Keel: a later head can replace it, and a registration of the application always wins over
/// it. The tag, not the type, is what the policy reads — an application may register an implementation Keel
/// ships itself, with its own folder or its own setting, and that descriptor belongs to the application.
/// <see cref="Keel.Runtime.IKeelDefault"/> declares the same fact for the type of an implementation Keel ships.
/// </para>
/// <para>
/// <see cref="ForceKeelDefault(IServiceCollection, ServiceDescriptor)"/> is the single exception and belongs only to a port the head cannot work
/// without: picture-in-picture, the notifications of the system and the foreground session of Android. These
/// implementations are bound to the activity, the delegate or the player layer of the head, and a substitute
/// would leave the rest of the head — the capability set, the permission request — pointing at an instance
/// nothing else uses. Every such call names its reason in the XML documentation of the head.
/// </para>
/// </remarks>
public static class KeelDefaults
{
    // The layers of the heads: a head replaces the defaults of the layers below it and never those above, so
    // the order of the calls does not matter. A platform head is 2, the desktop head is 1 and the core is 0.
    internal const int CoreLayer = 0;
    internal const int DesktopLayer = 1;
    internal const int PlatformLayer = 2;

    /// <summary>
    /// Answers whether the descriptor is a default of Keel, which a head may replace, rather than a
    /// registration of the application, which it must leave alone.
    /// </summary>
    /// <param name="descriptor">Descriptor to inspect.</param>
    /// <returns><c>true</c> for a descriptor a head registered through this class; <c>false</c> for a
    /// registration of the application.</returns>
    public static bool IsDefault(ServiceDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        return descriptor is KeelDefaultDescriptor;
    }

    /// <summary>
    /// Registers a default of Keel unless the port already has an answer, whether that answer belongs to the
    /// application or to a head that ran earlier.
    /// </summary>
    /// <remarks>
    /// The core uses this method: it is the lowest layer, so it never replaces a head that was registered before
    /// it, and it still leaves a later head free to replace its default through
    /// <see cref="ReplaceKeelDefault(IServiceCollection, ServiceDescriptor)"/>.
    /// </remarks>
    /// <param name="services">The container.</param>
    /// <param name="descriptor">Descriptor of the default.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection TryAddKeelDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (services.Any(existing => existing.ServiceType == descriptor.ServiceType))
        {
            return services;
        }

        services.Add(KeelDefaultDescriptor.Create(descriptor, CoreLayer));

        return services;
    }

    /// <summary>
    /// Registers the implementation of a head in place of the defaults of Keel and leaves the registrations of
    /// the application untouched.
    /// </summary>
    /// <remarks>
    /// When the application already registered the port, nothing is added: a later descriptor would win over the
    /// one of the application, which is exactly what this policy forbids. A default of a layer above the caller
    /// — the platform head of a phone, for example — also stays, which is what makes the order of the calls
    /// irrelevant. Every other descriptor of the service type is removed, so the container holds one answer and
    /// not a stack of them, and the head descriptor is added.
    /// </remarks>
    /// <param name="services">The container.</param>
    /// <param name="descriptor">Descriptor of the implementation of the head.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection ReplaceKeelDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor) => services.ReplaceKeelDefault(descriptor, CoreLayer);

    internal static IServiceCollection ReplaceKeelDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor,
      int layer)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (services.Any(existing =>
              existing.ServiceType == descriptor.ServiceType && !IsDefault(existing)))
        {
            return services;
        }

        if (HasHigherDefault(services, descriptor.ServiceType, layer))
        {
            return services;
        }

        services.RemoveAll(descriptor.ServiceType);
        services.Add(KeelDefaultDescriptor.Create(descriptor, layer));

        return services;
    }

    /// <summary>
    /// Registers an implementation the head cannot work without, even when the application registered its own.
    /// </summary>
    /// <remarks>
    /// The exception is narrow and named: picture-in-picture, the notifications of the system and the foreground
    /// session of Android. Each of them is bound to the object of the head — the activity, the delegate of the
    /// notification center, the player layer — and the rest of the head is built around that same instance. A
    /// port that does not have this property is registered with
    /// <see cref="ReplaceKeelDefault(IServiceCollection, ServiceDescriptor)"/>.
    /// </remarks>
    /// <param name="services">The container.</param>
    /// <param name="descriptor">Descriptor of the implementation of the head.</param>
    /// <returns>The same container, for chaining.</returns>
    public static IServiceCollection ForceKeelDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor) => services.ForceKeelDefault(descriptor, CoreLayer);

    internal static IServiceCollection ForceKeelDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor,
      int layer)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(descriptor);

        if (HasHigherDefault(services, descriptor.ServiceType, layer))
        {
            return services;
        }

        for (var index = services.Count - 1; index >= 0; index--)
        {
            if (services[index].ServiceType == descriptor.ServiceType)
            {
                services.RemoveAt(index);
            }
        }

        services.Add(KeelDefaultDescriptor.Create(descriptor, layer));

        return services;
    }

    internal static IServiceCollection ReplaceDesktopDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor) => services.ReplaceKeelDefault(descriptor, DesktopLayer);

    internal static IServiceCollection ReplacePlatformDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor) => services.ReplaceKeelDefault(descriptor, PlatformLayer);

    internal static IServiceCollection ForcePlatformDefault(
      this IServiceCollection services,
      ServiceDescriptor descriptor) => services.ForceKeelDefault(descriptor, PlatformLayer);

    private static bool HasHigherDefault(IServiceCollection services, Type serviceType, int layer) =>
      services.Any(existing =>
        existing.ServiceType == serviceType
        && IsDefault(existing)
        && ((KeelDefaultDescriptor)existing).Layer > layer);

    private static void RemoveAll(this IServiceCollection services, Type serviceType)
    {
        for (var index = services.Count - 1; index >= 0; index--)
        {
            if (services[index].ServiceType == serviceType)
            {
                services.RemoveAt(index);
            }
        }
    }
}

/// <summary>
/// A descriptor of a default Keel registered. A descriptor of a factory has no implementation type to inspect,
/// so the policy cannot ask the type of the implementation whether it carries <see cref="Keel.Runtime.IKeelDefault"/>;
/// the tag of the descriptor is the answer, and the marker interface declares the same fact for a type.
/// </summary>
internal sealed class KeelDefaultDescriptor : ServiceDescriptor
{
    private KeelDefaultDescriptor(
      Type serviceType,
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type implementationType,
      ServiceLifetime lifetime,
      int layer)
      : base(serviceType, implementationType, lifetime)
    {
        Layer = layer;
    }

    private KeelDefaultDescriptor(Type serviceType, object instance, int layer)
      : base(serviceType, instance)
    {
        Layer = layer;
    }

    private KeelDefaultDescriptor(
      Type serviceType,
      Func<IServiceProvider, object> factory,
      ServiceLifetime lifetime,
      int layer)
      : base(serviceType, factory, lifetime)
    {
        Layer = layer;
    }

    internal int Layer { get; }

    internal static ServiceDescriptor Create(ServiceDescriptor descriptor, int layer)
    {
        ArgumentNullException.ThrowIfNull(descriptor);

        if (descriptor is KeelDefaultDescriptor || descriptor.IsKeyedService)
        {
            return descriptor;
        }

        if (descriptor.ImplementationType is { } implementationType)
        {
            return new KeelDefaultDescriptor(descriptor.ServiceType, implementationType, descriptor.Lifetime, layer);
        }

        if (descriptor.ImplementationInstance is { } instance)
        {
            return new KeelDefaultDescriptor(descriptor.ServiceType, instance, layer);
        }

        var factory = descriptor.ImplementationFactory;

        return factory is null
          ? descriptor
          : new KeelDefaultDescriptor(descriptor.ServiceType, factory, descriptor.Lifetime, layer);
    }
}
