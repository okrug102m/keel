using Keel.Abstractions;
using Keel.Web;

namespace Keel.Services;

/// <summary>
/// <see cref="IBackRouter"/> of the browser: the same chain as everywhere else, connected to the back button of
/// the tab.
/// </summary>
/// <remarks>
/// <para>
/// The chain itself is <see cref="BackRouter"/>; this type owns the one thing the page adds — a listener on the
/// history of the tab. While the application is open it keeps a spare entry on the history, so a back step stays
/// inside the page; the step is handed to the chain, and only when the chain has nothing to close does the
/// browser leave the page, which is what it would have done without the application.
/// </para>
/// <para>
/// The listener is installed on the first request of <see cref="IBackRouter"/>, which the root of the
/// application makes when it joins the visual tree. The delegate is held by this instance for its lifetime,
/// because the page keeps a reference to the .NET function.
/// </para>
/// </remarks>
public sealed class WebBackRouter : IBackRouter, IKeelDefault
{
    private readonly BackRouter _router;
    private readonly Func<bool> _step;

    /// <summary>Creates the router over the chain of overlays and screens and starts listening to the tab.</summary>
    /// <param name="router">Chain that decides what one back step closes.</param>
    public WebBackRouter(BackRouter router)
    {
        ArgumentNullException.ThrowIfNull(router);

        _router = router;
        _step = Step;

        _ = ConnectAsync();
    }

    /// <inheritdoc />
    public bool GoBack() => _router.GoBack();

    private bool Step() => _router.GoBack();

    private async Task ConnectAsync()
    {
        try
        {
            await WebInterop.Ready.ConfigureAwait(true);
            WebInterop.EnableBack(_step);
        }
        catch
        {
            // Страница без истории или модуль не загрузился: навигация внутри приложения работает как раньше.
        }
    }
}
