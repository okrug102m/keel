using System.Windows;
using System.Windows.Controls;
using Keel.Abstractions;
using Keel.Views;

namespace Keel.Wpf.Tests;

/// <summary>
/// The control that turns the desktop back gestures into one step of the Keel chain.
/// </summary>
public class BackRequestHandlerTests
{
    [Fact]
    public void RoutesTheRequestThroughTheRouter()
    {
        var (listening, routed, calls) = UiThread.Run(() =>
        {
            var router = new RecordingRouter();
            var handler = new BackRequestHandler();
            handler.Attach(router);
            var window = new Window { Content = new Grid() };
            ((Grid)window.Content).Children.Add(handler);
            window.Show();

            var isListening = handler.IsListening;
            var handled = handler.GoBack();

            window.Close();

            return (isListening, handled, router.Calls);
        });

        Assert.True(listening);
        Assert.True(routed);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void ReportsFalseWhenTheChainHasNothingToClose()
    {
        var routed = UiThread.Run(() =>
        {
            var handler = new BackRequestHandler();
            handler.Attach(new RecordingRouter { Result = false });
            var window = new Window { Content = handler };
            window.Show();

            var result = handler.GoBack();

            window.Close();

            return result;
        });

        Assert.False(routed);
    }

    /// <summary>
    /// Router that only counts the calls and answers what the test says.
    /// </summary>
    private sealed class RecordingRouter : IBackRouter
    {
        public bool Result { get; set; } = true;

        public int Calls { get; private set; }

        public bool GoBack()
        {
            Calls++;

            return Result;
        }
    }
}
