namespace Keel.Abstractions.Services;

/// <summary>
/// One event channel for the whole application, next to the per-screen <see cref="Keel.Abstractions.Services.IMessengerService"/>: a
/// message that outlives a screen — a sign-out, a theme change, a connection that came back — is published
/// here, so a subscriber of another screen receives it.
/// </summary>
/// <remarks>
/// The lifetime is the difference: <see cref="Keel.Abstractions.Services.IMessengerService"/> is scoped and dies with its screen, this
/// one is a singleton and lives as long as the application. Subscriptions keep the same rules, so a strong
/// or asynchronous handler still has to be disposed.
/// </remarks>
/// <example>
/// <code>
/// // A screen subscribes to an application-wide event.
/// _subscriptions.Add(application.Subscribe&lt;SignedOut&gt;(OnSignedOut));
///
/// // Any screen publishes it.
/// application.Publish(new SignedOut());
/// </code>
/// </example>
public interface IApplicationMessenger : IMessengerService
{
}
