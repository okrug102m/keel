namespace Keel.Abstractions.Hosts;

/// <summary>
/// Contract the <c>[MessageHandler]</c> generator implements: the framework calls it when a managed object is
/// created and disposes the returned subscriptions when the object is destroyed.
/// </summary>
/// <remarks>
/// The two channels are passed in rather than resolved by the object, so an object created outside a
/// container simply has no messages instead of a hidden dependency on a service locator.
/// </remarks>
public interface IMessageHandlerHost
{
    /// <summary>
    /// Subscribes the handlers declared with <c>[MessageHandler]</c>.
    /// </summary>
    /// <param name="screen">Channel of the screen; <c>null</c> skips handlers of the screen scope.</param>
    /// <param name="application">Channel of the application; <c>null</c> skips application handlers.</param>
    /// <returns>Subscriptions to release when the object is destroyed.</returns>
    IDisposable AttachMessages(IMessengerService? screen, IApplicationMessenger? application);
}
