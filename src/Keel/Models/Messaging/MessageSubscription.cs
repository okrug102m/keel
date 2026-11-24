

namespace Keel.Models.Messaging;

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
    /// Receives the message only when the filter returns true; <c>null</c> means every message. Prefer
    /// <see cref="Keel.Models.Messaging.MessageSubscription{T}"/>: it hands the message over already typed, without a cast.
    /// </summary>
    public Func<object, bool>? Filter { get; init; }

    /// <summary>
    /// When true the handler runs on the UI thread through <see cref="Keel.Abstractions.Services.IUiDispatcher"/>.
    /// </summary>
    public bool DispatchToUi { get; init; }

    /// <summary>
    /// What happens when this handler throws.
    /// </summary>
    public MessageErrorPolicy Errors { get; init; } = MessageErrorPolicy.Throw;
}
