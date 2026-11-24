using Keel.Abstractions;
using Keel.Services;

namespace Keel.Web;

/// <summary>
/// <see cref="IConnectivityService"/> of a page: the answer of <c>navigator.onLine</c> and the <c>online</c> and
/// <c>offline</c> events of the browser.
/// </summary>
/// <remarks>
/// <para>
/// "Online" is what the browser says about its own network stack, not whether a particular server answers:
/// a captive portal, a down API or a blocked request still count as online. That is the same meaning the
/// desktop implementation gives, and the reason a screen that needs a reachable server checks the result of
/// the request as well.
/// </para>
/// <para>
/// The page is asked through the bridge, and the bridge is imported asynchronously: until it is ready the state
/// is the optimistic <c>true</c> a page loaded from a server starts with. The first answer of the browser
/// replaces it, and raises <see cref="IConnectivityService.ConnectivityChanged"/> when the two differ.
/// </para>
/// <para>
/// The subscription is the <c>online</c> and <c>offline</c> events only — no timer, no probe. The listeners are
/// installed once and dropped when the last handler unsubscribes.
/// </para>
/// </remarks>
public sealed class ConnectivityService : ConnectivityServiceBase, IKeelDefault
{
    private readonly Action<bool> _change;
    private int _generation;

    /// <summary>Creates the service; the state of the page arrives with the bridge.</summary>
    public ConnectivityService()
      : this(null)
    {
    }

    /// <summary>
    /// Creates the service and raises the event on the UI thread of <paramref name="dispatcher"/>; the
    /// <c>online</c> and <c>offline</c> events of the browser may arrive on another thread.
    /// </summary>
    /// <param name="dispatcher">Dispatcher of the head; <c>null</c> keeps the thread of the browser.</param>
    public ConnectivityService(IUiDispatcher? dispatcher)
      : base(true, dispatcher)
    {
        _change = OnChange;

        // The first answer of the page arrives before the first read when the application is far enough along.
        _ = RefreshAsync();
    }

    /// <inheritdoc />
    protected override void StartListening() => _ = ApplyAsync(true, Interlocked.Increment(ref _generation));

    /// <inheritdoc />
    protected override void StopListening() => _ = ApplyAsync(false, Interlocked.Increment(ref _generation));

    private async Task RefreshAsync()
    {
        try
        {
            await WebInterop.Ready.ConfigureAwait(true);
            Update(WebInterop.IsOnline());
        }
        catch
        {
            // A page policy that forbids the module keeps the last known state: the application still runs.
        }
    }

    private async Task ApplyAsync(bool listen, int generation)
    {
        try
        {
            await WebInterop.Ready.ConfigureAwait(true);

            // The subscription may have been removed while the module was loading; the later call wins.
            if (generation != Volatile.Read(ref _generation))
            {
                return;
            }

            if (!listen)
            {
                WebInterop.DisableConnectivity();

                return;
            }

            WebInterop.EnableConnectivity(_change);
            Update(WebInterop.IsOnline());
        }
        catch
        {
            // A page policy that forbids the module keeps the last known state: the application still runs.
        }
    }

    private void OnChange(bool isOnline) => Update(isOnline);
}
