
namespace Keel.Services.Navigation;

/// <summary>
/// Closing, destroying and releasing a navigation element. Kept apart from the stack so every exit path
/// — normal close, failed navigation, cache eviction, shutdown — runs the same hooks in the same order.
/// </summary>
internal static class NavigationLifetime
{
    public static async Task ReleaseElementAsync(NavigationElement element)
    {
        try
        {
            await element.PauseAsync().ConfigureAwait(true);
            element.ViewModel.OnDestroy();

            // The lifetime token is still alive here: the hook may still need it to finish.
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Destroys a screen that never finished opening. Cleanup failures are swallowed: the navigation
    /// failure is the one the caller has to see.
    /// </summary>
    public static async Task DestroyElementAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch
        {
            // The original navigation exception is rethrown by the caller.
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Destroys a cached screen that leaves the cache: the same hooks as a normal close, without touching the
    /// history. The screen is released by the task, so the caller is never blocked on an asynchronous hook.
    /// </summary>
    public static void DestroyCached(NavigationElement element) => Start(DestroyCachedAsync(element));

    /// <summary>
    /// Destroys one screen of a stack that is going away: a failure does not stop the shutdown and does not
    /// stay silent, and the scope is disposed whatever the hooks do.
    /// </summary>
    public static async Task ShutdownElementAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        catch (Exception exception)
        {
            Report(exception);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Destroys a screen whose stack is going away. The caller is not the UI thread necessarily; the task
    /// finishes on its own and every failure goes to <see cref="KeelRuntime.UnhandledError"/>, never back to
    /// the shutdown path.
    /// </summary>
    public static void StartShutdown(NavigationElement element)
    {
        try
        {
            Start(ShutdownElementAsync(element));
        }
        catch (Exception exception)
        {
            Report(exception);
        }
    }

    public static async Task DestroyCachedAsync(NavigationElement element)
    {
        try
        {
            element.Pause();
            element.ViewModel.OnDestroy();
            await element.ViewModel.OnDestroyAsync(element.LifetimeToken).ConfigureAwait(true);
        }
        finally
        {
            element.CancelLifetime();
            element.DisposeScopes();
            element.Scope.Dispose();
            Release(element);
        }
    }

    /// <summary>
    /// Runs an operation started by a synchronous method. A task that already finished keeps the old
    /// behaviour, including its exception; a task that is still running is left to finish on its own, so the
    /// calling thread — usually the UI thread — is never blocked and cannot deadlock.
    /// </summary>
    public static void Start(Task task)
    {
        if (task.IsCompleted)
        {
            task.GetAwaiter().GetResult();
            return;
        }

        // The application sink will see the error: it does not come back here, the thread is released.
        task.FireAndForget();
    }

    /// <summary>
    /// Routes a failure of the shutdown to the application receiver; a broken receiver does not abort the
    /// release of the remaining screens.
    /// </summary>
    internal static void Report(Exception exception)
    {
        try
        {
            KeelRuntime.UnhandledError?.Invoke(exception);
        }
        catch (Exception)
        {
            // The sink failed: the original error will not come back, but the screen is still released.
        }
    }

    private static void Release(NavigationElement element) => ScreenOwnership.Release(element.ViewModel);
}
