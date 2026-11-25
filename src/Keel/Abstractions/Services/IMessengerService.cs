
namespace Keel.Abstractions.Services;

/// <summary>
/// In-process publish/subscribe channel: one channel per screen, so subscribers die with the screen and the
/// message type is the only contract between them.
/// </summary>
/// <remarks>
/// <para>
/// Thread model: <see cref="Publish{T}"/> invokes synchronous handlers on the calling thread. Asynchronous
/// handlers and handlers with <see cref="Keel.Models.Messaging.MessageSubscription.DispatchToUi"/> are awaited;
/// on the UI thread such a channel is refused instead of blocking, while a background caller may wait without
/// freezing the UI. <see cref="PublishAsync{T}"/> never blocks and returns a task that completes after every
/// handler; await it, or pass it to <c>Keel.Tasks.TaskExtensions.FireAndForget</c> when nobody will.
/// </para>
/// <para>
/// A failure with <see cref="Keel.Models.Messaging.MessageErrorPolicy.Throw"/> is reported to
/// <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/> and then rethrown by <see cref="Publish{T}"/>; an
/// awaited <see cref="PublishAsync{T}"/> observes it as a faulted task instead.
/// </para>
/// </remarks>
public interface IMessengerService : IDisposable
{
    /// <summary>
    /// Delivers <paramref name="message"/> to every subscriber of <typeparamref name="T"/> without leaving
    /// the caller: handlers run one after another, and asynchronous ones are waited for.
    /// </summary>
    /// <remarks>
    /// A background caller waits only for its own publish; the UI thread stays free. On the UI thread a
    /// channel with an asynchronous handler is refused, and a synchronous UI-dispatched handler runs inline.
    /// Failures are reported to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/> before the
    /// <see cref="AggregateException"/> is thrown.
    /// </remarks>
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
    /// Delivers <paramref name="message"/> and waits for asynchronous handlers without blocking the caller.
    /// </summary>
    /// <remarks>
    /// The returned task is faulted by a <see cref="Keel.Models.Messaging.MessageErrorPolicy.Throw"/> failure;
    /// await it to observe that failure. When the task is fire-and-forget, use
    /// <c>Keel.Tasks.TaskExtensions.FireAndForget</c> so it reaches
    /// <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>.
    /// </remarks>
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
