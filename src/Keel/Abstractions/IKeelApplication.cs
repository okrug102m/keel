namespace Keel.Abstractions;

/// <summary>
/// Composition root a control can reach without a constructor: XAML creates the control, so
/// <c>Application.Current</c> is the only place where the container is available. The platform
/// <c>ConfigurableApplication</c> of both packages implements it, so a control depends on this contract and
/// not on a concrete application class.
/// </summary>
public interface IKeelApplication
{
    /// <summary>
    /// Container of the application; <c>null</c> before the framework initialization has run.
    /// </summary>
    IServiceProvider? Services { get; }
}
