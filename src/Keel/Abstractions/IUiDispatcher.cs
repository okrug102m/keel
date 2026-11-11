namespace Keel.Abstractions;

/// <summary>
/// Marshals work onto the UI thread. The core never touches a framework dispatcher directly: WPF and
/// Avalonia register their own implementation, tests register <see cref="Services.ImmediateUiDispatcher"/>.
/// </summary>
public interface IUiDispatcher
{
    /// <summary>
    /// True when the calling thread is the UI thread, so a caller can skip the round trip.
    /// </summary>
    bool IsOnUiThread { get; }

    /// <summary>
    /// Queues <paramref name="action"/> and returns immediately.
    /// </summary>
    void Post(Action action);

    /// <summary>
    /// Runs <paramref name="action"/> on the UI thread and completes when it returns.
    /// </summary>
    Task InvokeAsync(Action action);

    /// <summary>
    /// Runs <paramref name="action"/> on the UI thread and returns its result.
    /// </summary>
    Task<T> InvokeAsync<T>(Func<T> action);

    /// <summary>
    /// Runs the asynchronous <paramref name="action"/> on the UI thread and awaits it.
    /// </summary>
    Task InvokeAsync(Func<Task> action);
}
