using Microsoft.CodeAnalysis;

namespace Keel.Generators.Infrastructure;

/// <summary>
/// A source location that does not participate in model equality: Roslyn creates a new object for every
/// parse, and a positional <see cref="Location"/> would make every IDE keystroke look like a new model.
/// Diagnostics still receive the real location.
/// </summary>
internal readonly struct LocationRef
{
    public LocationRef(Location? value) => Value = value;

    public Location? Value { get; }

    public static implicit operator LocationRef(Location? location) => new(location);

    public static implicit operator Location?(LocationRef location) => location.Value;

    public override bool Equals(object? obj) => obj is LocationRef;

    public override int GetHashCode() => 0;
}
