namespace Keel.Abstractions.Views;

/// <summary>
/// Optional companion of <see cref="IRouteTable"/>: a table that can list its routes, so the composition can
/// report a route declared by two sources instead of silently preferring one.
/// </summary>
public interface IRouteTableNames
{
    /// <summary>Routes the table knows.</summary>
    IReadOnlyCollection<string> Routes { get; }
}
