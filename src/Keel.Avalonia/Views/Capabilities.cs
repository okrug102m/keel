using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;

using Keel.Models;

namespace Keel.Views;

/// <summary>
/// Publishes what the running application can do — <see cref="Models.Capability"/> — as an inherited
/// attached property, so a view reads it where it is used: <c>keel:VisibleWhen.Capability="Share"</c>.
/// </summary>
/// <remarks>
/// <see cref="ApplicationRoot"/> publishes the set once from <see cref="ICapabilityService"/> of the container.
/// Nothing is supported until it does: a view that needs a feature nobody declared keeps it hidden, which is
/// better than a button that does nothing.
/// </remarks>
public static class Capabilities
{
    /// <summary>Identifies the features of the application the control is part of.</summary>
    public static readonly AttachedProperty<Capability> SupportedProperty =
      AvaloniaProperty.RegisterAttached<Control, Control, Capability>("Supported", inherits: true);

    /// <summary>Reads the features of the application the control is part of.</summary>
    /// <param name="target">Control in the tree of a host.</param>
    /// <returns>The set the host published; <see cref="Capability.None"/> when nothing did.</returns>
    public static Capability GetSupported(AvaloniaObject target) => target.GetValue(SupportedProperty);

    /// <summary>Sets the features of the application; a host publishes them once for its subtree.</summary>
    /// <param name="target">Control that owns the subtree.</param>
    /// <param name="value">Features the running application has.</param>
    public static void SetSupported(AvaloniaObject target, Capability value) =>
      target.SetValue(SupportedProperty, value);

    /// <summary>Whether the control belongs to an application that can do <paramref name="capability"/>.</summary>
    /// <param name="target">Control in the tree of a host.</param>
    /// <param name="capability">Feature a view needs.</param>
    /// <returns><c>true</c> when the host declared all of it.</returns>
    public static bool Supports(AvaloniaObject target, Capability capability) =>
      (GetSupported(target) & capability) == capability;
}
