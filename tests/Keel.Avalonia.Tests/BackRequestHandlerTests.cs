using Avalonia;
using Avalonia.Controls;
using Keel.Abstractions;
using Keel.Services;
using Keel.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Keel.Avalonia.Tests;

/// <summary>
/// The control that turns the platform back request into one step of the Keel chain.
/// </summary>
public class BackRequestHandlerTests
{
    [Fact]
    public void RoutesTheRequestThroughTheRouter() => AvaloniaTestHost.Run(() =>
    {
        var router = new RecordingRouter();
        var handler = new BackRequestHandler();
        handler.Attach(router);
        var window = new Window { Content = handler };
        window.Show();

        Assert.True(handler.IsListening);
        Assert.True(handler.GoBack());
        Assert.Equal(1, router.Calls);

        window.Content = null;

        Assert.False(handler.IsListening);
    });

    [Fact]
    public void ReportsFalseWhenTheChainHasNothingToClose() => AvaloniaTestHost.Run(() =>
    {
        var handler = new BackRequestHandler();
        handler.Attach(new RecordingRouter { Result = false });
        var window = new Window { Content = handler };
        window.Show();

        Assert.False(handler.GoBack());
    });

    [Fact]
    public void BackRouter_IsRegisteredByThePlatform() => AvaloniaTestHost.Run(() =>
    {
        var application = (TestApp)Application.Current!;

        var router = application.AppContainer!.GetRequiredService<IBackRouter>();

        Assert.IsType<BackRouter>(router);
    });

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
