using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// Dispatcher for code without a UI thread: tests, a console host, a background service. Everything runs
/// inline on the calling thread, so the ordering stays deterministic.
/// </summary>
public sealed class ImmediateUiDispatcher : IUiDispatcher, IKeelDefault
{
    /// <inheritdoc />
    public bool IsOnUiThread => true;

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        action();
    }

    /// <inheritdoc />
    public Task InvokeAsync(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        action();
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return Task.FromResult(action());
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return action();
    }

    /// <inheritdoc />
    public void Send(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        action();
    }

    /// <inheritdoc />
    public T Send<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return action();
    }
}
