namespace AvaloniaApp.Models;

/// <summary>Message of the screen channel: the screen publishes it and handles it itself.</summary>
/// <param name="At">When it was sent, so the log shows the order.</param>
public sealed record Ping(DateTimeOffset At);

/// <summary>Message of the application channel: it outlives the screen that sent it.</summary>
/// <param name="Text">What to show.</param>
public sealed record Notice(string Text);

/// <summary>Request of the request-response pair of the message channel.</summary>
/// <param name="Question">What is being asked.</param>
public sealed record Ask(string Question);
