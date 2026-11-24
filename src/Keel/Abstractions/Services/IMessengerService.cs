
namespace Keel.Abstractions.Services;

/// <summary>
/// In-process publish/subscribe channel: one channel per screen, so subscribers die with the screen and the
/// message type is the only contract between them.
/// </summary>
public interface IMessengerService : IDisposable
{
    /// <summary>
    /// Delivers <paramref name="message"/> to every subscriber of <typeparamref name="T"/> without leaving
    /// the caller: handlers run one after another, and asynchronous ones are waited for.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// The channel has an asynchronous subscriber and the call happens on the UI thread, where waiting
    /// would block the continuation of that subscriber. Such a channel is published through
    /// <see cref="PublishAsync{T}"/>.
    /// </exception>
    /// <exception cref="AggregateException">
    /// A handler failed and its <see cref="Keel.Models.Messaging.MessageSubscription.Errors"/> is
    /// <see cref="Keel.Models.Messaging.MessageErrorPolicy.Throw"/>.
    /// </exception>
    void Publish<T>(T message);

    /// <summary>
    /// Delivers <paramref name="message"/> and waits for asynchronous handlers.
    /// </summary>
    Task PublishAsync<T>(T message, CancellationToken cancellationToken = default);

    /// <summary>
    /// Subscribes a weak handler and returns the subscription.
    /// </summary>
    IDisposable Subscribe<T>(Action<T> handler);

    /// <summary>
    /// Subscribes with explicit options: strong or weak, filtered, marshalled to the UI thread.
    /// </summary>
    IDisposable Subscribe<T>(Action<T> handler, MessageSubscription options);

    /// <summary>
    /// Subscribes with typed options, so <see cref="Keel.Models.Messaging.MessageSubscription{T}.Filter"/> receives the message
    /// without a cast. The default implementation adapts them for a channel that has no typed overload.
    /// </summary>
    IDisposable Subscribe<T>(Action<T> handler, MessageSubscription<T> options)
    {
        ArgumentNullException.ThrowIfNull(handler);
        ArgumentNullException.ThrowIfNull(options);

        var filter = options.Filter;

        return Subscribe(handler, new MessageSubscription
        {
            Weak = options.Weak,
            Filter = filter is null ? null : message => filter((T)message!),
            DispatchToUi = options.DispatchToUi,
            Errors = options.Errors,
        });
    }

    /// <summary>
    /// Subscribes an asynchronous handler; the publish completes only when the handler does.
    /// </summary>
    IDisposable Subscribe<T>(Func<T, CancellationToken, Task> handler, MessageSubscription? options = null);

    /// <summary>
    /// Removes a handler subscribed through <see cref="Subscribe{T}(Action{T})"/>.
    /// </summary>
    void Unsubscribe<T>(Action<T> handler);

    /// <summary>
    /// Answers a request: the first responder of <typeparamref name="TRequest"/> returns the response.
    /// </summary>
    IDisposable Respond<TRequest, TResponse>(Func<TRequest, TResponse> responder);

    /// <summary>
    /// Sends a request and returns the response of the registered responder.
    /// </summary>
    /// <exception cref="InvalidOperationException">No responder is registered.</exception>
    Task<TResponse> RequestAsync<TRequest, TResponse>(TRequest request, CancellationToken cancellationToken = default);
}
