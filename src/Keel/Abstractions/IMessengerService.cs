namespace Keel.Abstractions;

/// <summary>
/// In-process publish/subscribe channel: one channel per screen, so subscribers die with the screen and the
/// message type is the only contract between them.
/// </summary>
public interface IMessengerService : IDisposable
{
    /// <summary>
    /// Delivers <paramref name="message"/> to every subscriber of <typeparamref name="T"/>.
    /// </summary>
    /// <exception cref="AggregateException">
    /// A handler failed and its <see cref="MessageSubscription.Errors"/> is
    /// <see cref="MessageErrorPolicy.Throw"/>.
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

/// <summary>
/// How a subscription behaves.
/// </summary>
public sealed record MessageSubscription
{
    /// <summary>
    /// When true (default) the target is held weakly: a view model that forgot to unsubscribe can still be
    /// collected, and dead subscriptions are pruned on the next publish. Method groups only — a closure
    /// would be collected immediately, so it is rejected.
    /// </summary>
    public bool Weak { get; init; } = true;

    /// <summary>
    /// Receives the message only when the filter returns true; <c>null</c> means every message.
    /// </summary>
    public Func<object, bool>? Filter { get; init; }

    /// <summary>
    /// When true the handler runs on the UI thread through <see cref="IUiDispatcher"/>.
    /// </summary>
    public bool DispatchToUi { get; init; }

    /// <summary>
    /// What happens when this handler throws.
    /// </summary>
    public MessageErrorPolicy Errors { get; init; } = MessageErrorPolicy.Throw;
}

/// <summary>
/// Error policy of one subscription.
/// </summary>
public enum MessageErrorPolicy
{
    /// <summary>
    /// Collect the exception and throw <see cref="AggregateException"/> after every handler has run.
    /// </summary>
    Throw,

    /// <summary>
    /// Swallow the exception so one broken subscriber cannot break the others.
    /// </summary>
    Ignore,
}
