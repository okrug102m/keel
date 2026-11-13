using System.Runtime.ExceptionServices;
using System.Windows.Threading;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Keel.Wpf.Tests;

/// <summary>
/// Runs WPF code on one shared STA thread with a live dispatcher: an <see cref="System.Windows.Application"/>
/// and every control are thread affine, so all tests have to share the same thread.
/// </summary>
internal static class UiThread
{
    private static readonly Lazy<Dispatcher> Session = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);

    private static Dispatcher Start()
    {
        Dispatcher? dispatcher = null;
        using var ready = new ManualResetEventSlim(false);

        var thread = new Thread(() =>
        {
            dispatcher = Dispatcher.CurrentDispatcher;
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(dispatcher));
            TestApp.Start();
            ready.Set();
            Dispatcher.Run();
        })
        {
            IsBackground = true,
        };

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        ready.Wait();

        return dispatcher!;
    }

    /// <summary>
    /// Executes <paramref name="action"/> on the UI thread and rethrows its exception on the test thread.
    /// </summary>
    public static void Run(Action action)
    {
        Exception? failure = null;

        Session.Value.Invoke(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });

        if (failure != null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    public static T Run<T>(Func<T> action)
    {
        T result = default!;

        // Явный Action: лямбда с присваиванием подходит и к Func<T>, и голый вызов выбрал бы эту же
        // перегрузку — с бесконечной рекурсией.
        Run(new Action(() => result = action()));

        return result;
    }
}
