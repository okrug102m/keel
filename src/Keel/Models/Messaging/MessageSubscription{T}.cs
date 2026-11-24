

namespace Keel.Models.Messaging;

/// <summary>
/// Typed options of one subscription: the same knobs as <see cref="Keel.Models.Messaging.MessageSubscription"/>, but
/// <see cref="Filter"/> receives the message itself, so the handler never casts it back.
/// </summary>
/// <typeparam name="T">Type of the message the subscription listens to.</typeparam>
public sealed record MessageSubscription<T>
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
    public Func<T, bool>? Filter { get; init; }

    /// <summary>
    /// When true the handler runs on the UI thread through <see cref="Keel.Abstractions.Services.IUiDispatcher"/>.
    /// </summary>
    public bool DispatchToUi { get; init; }

    /// <summary>
    /// What happens when this handler throws.
    /// </summary>
    public MessageErrorPolicy Errors { get; init; } = MessageErrorPolicy.Throw;
}
