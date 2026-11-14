namespace Keel.Abstractions;

/// <summary>
/// Marshals work onto the UI thread. The core never touches a framework dispatcher directly: the platform
/// package registers its own implementation, tests register <see cref="Services.ImmediateUiDispatcher"/>.
/// </summary>
public interface IUiDispatcher
{
    /// <summary>
    /// True when the calling thread is the UI thread, so a caller can skip the round trip.
    /// </summary>
    bool IsOnUiThread { get; }

    /// <summary>
    /// True when the calling thread is the UI thread. Same answer as <see cref="IsOnUiThread"/>, under the
    /// name every UI framework uses; an implementation that has a real dispatcher overrides it.
    /// </summary>
    bool CheckAccess() => IsOnUiThread;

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
