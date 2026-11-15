namespace Keel.Attributes;

/// <summary>
/// Names the screen for navigation by string: <c>[Route("orders")]</c> lets a deep link, a menu entry or a
/// restored session reach the screen without naming its type.
/// </summary>
/// <remarks>
/// The registration generator writes the route table of the assembly, and the container registers it, so
/// <c>INavigationService.NavigateToAsync("orders")</c> works from the first build. A route is literal: a
/// parameter is passed to the screen the usual way, through the navigation parameter.
/// </remarks>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class RouteAttribute : Attribute
{
    /// <summary>Names the screen.</summary>
    /// <param name="route">Text the navigation asks for, for example <c>orders</c> or <c>settings/profile</c>.</param>
    public RouteAttribute(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        Route = route;
    }

    /// <summary>Text the navigation asks for.</summary>
    public string Route { get; }
}
