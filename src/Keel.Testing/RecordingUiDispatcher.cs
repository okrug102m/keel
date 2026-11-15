using Keel.Abstractions;

namespace Keel.Testing;

/// <summary>
/// Dispatcher that queues work instead of posting it, so a test decides when the "UI thread" runs and can
/// assert that something was marshalled at all.
/// </summary>
public sealed class RecordingUiDispatcher : IUiDispatcher
{
    private readonly Queue<Action> _pending = new();

    /// <summary>
    /// Creates a dispatcher that claims to be on the calling thread, so nothing is queued until a test
    /// turns <see cref="IsOnUiThread"/> off.
    /// </summary>
    public RecordingUiDispatcher(bool isOnUiThread = false)
    {
        IsOnUiThread = isOnUiThread;
    }

    /// <inheritdoc />
    public bool IsOnUiThread { get; set; }

    /// <summary>
    /// Number of actions queued through <see cref="Post"/>.
    /// </summary>
    public int Posted { get; private set; }

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Posted++;
        _pending.Enqueue(action);
    }

    /// <inheritdoc />
    public Task InvokeAsync(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Posted++;

        if (IsOnUiThread)
        {
            action();
            return Task.CompletedTask;
        }

        var completion = new TaskCompletionSource();
        _pending.Enqueue(() =>
        {
            try
            {
                action();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });

        return completion.Task;
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        var completion = new TaskCompletionSource<T>();

        Post(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });

        return completion.Task;
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return InvokeAsync(() => action());
    }

    /// <inheritdoc />
    public void Send(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        // A test controls the queue, so a blocking call cannot wait for it: it runs now and is counted.
        Posted++;
        action();
    }

    /// <inheritdoc />
    public T Send<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Posted++;

        return action();
    }

    /// <summary>
    /// Runs everything that was queued, including work queued while draining.
    /// </summary>
    public void RunPending()
    {
        while (_pending.Count > 0)
        {
            _pending.Dequeue()();
        }
    }
}
