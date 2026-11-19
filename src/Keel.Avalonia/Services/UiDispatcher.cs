using Avalonia.Threading;
using Keel.Abstractions;

namespace Keel.Services;

/// <summary>
/// <see cref="IUiDispatcher"/> over <see cref="Dispatcher.UIThread"/>.
/// </summary>
public sealed class UiDispatcher : IUiDispatcher, IKeelDefault
{
    /// <inheritdoc />
    public bool CheckAccess() => IsOnUiThread;

    /// <inheritdoc />
    public bool IsOnUiThread => Dispatcher.UIThread.CheckAccess();

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        Dispatcher.UIThread.Post(action);
    }

    /// <inheritdoc />
    public Task InvokeAsync(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? Run(action) : Dispatcher.UIThread.InvokeAsync(action).GetTask();
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? Task.FromResult(action()) : Dispatcher.UIThread.InvokeAsync(action).GetTask();
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? action() : Dispatcher.UIThread.InvokeAsync(action);
    }

    /// <inheritdoc />
    public void Send(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (IsOnUiThread)
        {
            action();
            return;
        }

        Dispatcher.UIThread.InvokeAsync(action).GetTask().GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public T Send<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread
          ? action()
          : Dispatcher.UIThread.InvokeAsync(action).GetTask().GetAwaiter().GetResult();
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
