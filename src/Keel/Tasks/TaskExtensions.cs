
namespace Keel.Tasks;

/// <summary>
/// Starts a task without awaiting it and keeps its failure observable, which is what
/// <c>async void</c> and <c>_ = SomethingAsync()</c> fail at.
/// </summary>
public static class TaskExtensions
{
    /// <summary>
    /// Runs <paramref name="task"/> without waiting for it. A failure goes to
    /// <paramref name="onError"/> and then to <see cref="Keel.Runtime.KeelRuntime.UnhandledError"/>; a cancellation of a
    /// task that was actually cancelled is not a failure.
    /// </summary>
    /// <param name="task">The task to observe.</param>
    /// <param name="onError">Optional receiver of the failure, called before the global one.</param>
    public static void FireAndForget(this Task task, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(task);

        if (task.IsCompletedSuccessfully)
        {
            // A successful task is already complete: nothing to observe and no state machine is needed.
            return;
        }

        if (task.IsCompleted)
        {
            ReportCompleted(task, onError);
            return;
        }

        // The returned task cannot fail: ObserveAsync swallows everything inside, so awaiting it
        // is not needed. It is neither async void nor a lost exception.
        _ = ObserveAsync(task, onError);
    }

    /// <summary>
    /// Same as <see cref="FireAndForget(Task, Action{Exception})"/> for a task with a result, which is
    /// dropped.
    /// </summary>
    /// <typeparam name="T">Type of the result that is dropped.</typeparam>
    /// <param name="task">The task to observe.</param>
    /// <param name="onError">Optional receiver of the failure.</param>
    public static void FireAndForget<T>(this Task<T> task, Action<Exception>? onError = null)
    {
        ArgumentNullException.ThrowIfNull(task);

        FireAndForget((Task)task, onError);
    }

    private static async Task ObserveAsync(Task task, Action<Exception>? onError)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (task.IsCanceled)
        {
            // Cancellation is the decision of whoever cancelled the token, not an error.
        }
        catch (Exception exception)
        {
            Report(exception, onError);
        }
    }

    private static void ReportCompleted(Task task, Action<Exception>? onError)
    {
        var aggregate = task.Exception;

        // A cancelled task carries no exception.
        if (aggregate is not null)
        {
            Report(aggregate.InnerException ?? aggregate, onError);
        }
    }

    private static void Report(Exception exception, Action<Exception>? onError)
    {
        if (onError is not null)
        {
            try
            {
                onError(exception);
            }
            catch (Exception)
            {
                // The handler failed: the original error matters more than a failure in the handler, so continue
                // with it.
            }
        }

        var unhandled = KeelRuntime.UnhandledError;

        if (unhandled is null)
        {
            return;
        }

        try
        {
            unhandled(exception);
        }
        catch (Exception)
        {
            // An error receiver must not bring the process down: it is the last one in the chain.
        }
    }
}
