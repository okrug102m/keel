namespace Keel.Models.Messaging;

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
