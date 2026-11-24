using System.Diagnostics.CodeAnalysis;
using Keel.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Services;

/// <summary>
/// The one place that calls <see cref="ActivatorUtilities"/>, so routes, dialogs and fragments share how a
/// run-time type is built and can replace the policy in a test.
/// </summary>
public sealed class TypeFactory : ITypeFactory
{
    /// <summary>Default factory for constructors that predate the injectable one.</summary>
    public static TypeFactory Instance { get; } = new();

    /// <inheritdoc />
    public object Create(
      [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] Type type,
      IServiceProvider services,
      params object?[] arguments)
    {
        ArgumentNullException.ThrowIfNull(type);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(arguments);

        return ActivatorUtilities.CreateInstance(services, type, arguments!);
    }
}
