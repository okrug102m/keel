using Keel.Abstractions;

using Keel.Models;

namespace Keel.Attributes;

/// <summary>
/// Turns a method into a subscriber of a message type: the generator adds an
/// <see cref="IMessageHandlerHost"/> implementation, and the framework subscribes the method when the screen,
/// fragment, dialog or window is created and unsubscribes when it is destroyed.
/// </summary>
/// <remarks>
/// <para>
/// The method takes exactly one parameter — the message — and returns <c>void</c> or <c>Task</c>, optionally
/// taking a trailing <see cref="CancellationToken"/>. The containing type must be <c>partial</c>.
/// </para>
/// <para>
/// A synchronous handler is subscribed weakly by default, so a forgotten unsubscribe cannot keep a screen
/// alive. An asynchronous handler is always strong — the state it awaits would be collected — and is
/// released with the screen.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// public sealed partial class InboxViewModel : ViewModel
/// {
///     [MessageHandler]
///     private void OnOrderUpdated(OrderUpdated message) { ... }
///
///     [MessageHandler(Scope = MessageScope.Application, DispatchToUi = true)]
///     private Task OnSignedOut(SignedOut message, CancellationToken token) { ... }
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
public sealed class MessageHandlerAttribute : Attribute
{
    /// <summary>
    /// True (default) holds the handler weakly; ignored for an asynchronous handler, which is always strong.
    /// </summary>
    public bool Weak { get; set; } = true;

    /// <summary>
    /// True runs the handler on the UI thread; false (default) keeps the thread that published the message.
    /// </summary>
    public bool DispatchToUi { get; set; }

    /// <summary>
    /// Channel the handler listens to; <see cref="MessageScope.Screen"/> by default.
    /// </summary>
    public MessageScope Scope { get; set; } = MessageScope.Screen;
}
