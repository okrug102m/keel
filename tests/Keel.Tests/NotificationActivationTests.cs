using Keel.Abstractions;
using Keel.Models;
using Keel.Services;
using Keel.Testing;
using Keel.Web;

namespace Keel.Tests;

/// <summary>
/// The tap on a notification reaches <see cref="INotificationService.Activated"/> on the UI thread: the
/// implementation posts it through <see cref="IUiDispatcher"/> instead of raising it on the thread of the page.
/// </summary>
public class NotificationActivationTests
{
    [Fact]
    public void Activated_RunsOnTheUiThreadOfTheDispatcher()
    {
        var dispatcher = new RecordingUiDispatcher();
        var service = new WebNotificationService(dispatcher);
        NotificationActivation? seen = null;

        service.Activated += (_, activation) => seen = activation;

        WebInterop.RaiseTap("order-42", "orders/42");

        Assert.Null(seen);
        Assert.Equal(1, dispatcher.Posted);

        dispatcher.RunPending();

        Assert.NotNull(seen);
        Assert.Equal("order-42", seen.Id);
        Assert.Equal("orders/42", seen.Payload);
    }
}
