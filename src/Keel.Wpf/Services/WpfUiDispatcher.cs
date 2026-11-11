using System.Windows;
using System.Windows.Threading;
using Keel.Abstractions;

namespace Keel.Wpf.Services;

/// <summary>
/// <see cref="IUiDispatcher"/> over the application dispatcher; falls back to the current thread's
/// dispatcher when the application has not started yet, which is what tests and designers need.
/// </summary>
public sealed class WpfUiDispatcher : IUiDispatcher
{
    private static Dispatcher Target => Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;

    /// <inheritdoc />
    public bool CheckAccess() => IsOnUiThread;

    /// <inheritdoc />
    public bool IsOnUiThread => Target.CheckAccess();

    /// <inheritdoc />
    public void Post(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        _ = Target.InvokeAsync(action);
    }

    /// <inheritdoc />
    public Task InvokeAsync(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? Run(action) : Target.InvokeAsync(action).Task;
    }

    /// <inheritdoc />
    public Task<T> InvokeAsync<T>(Func<T> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? Task.FromResult(action()) : Target.InvokeAsync(action).Task;
    }

    /// <inheritdoc />
    public Task InvokeAsync(Func<Task> action)
    {
        ArgumentNullException.ThrowIfNull(action);

        return IsOnUiThread ? action() : Target.InvokeAsync(action).Task.Unwrap();
    }

    private static Task Run(Action action)
    {
        action();
        return Task.CompletedTask;
    }
}
