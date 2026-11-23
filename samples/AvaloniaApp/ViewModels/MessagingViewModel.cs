using System.Collections.ObjectModel;
using AvaloniaApp.Models;
using AvaloniaApp.Services;
using AvaloniaApp.Views;
using Keel.Abstractions;
using Keel.Attributes;
using Keel.Models;
using Keel.ViewModels;

namespace AvaloniaApp.ViewModels;

/// <summary>
/// Message channel: a message of the screen stays in the screen, a message of the application outlives it, and
/// a request waits for the answer. Subscriptions are attributes, so nothing is subscribed by hand.
/// </summary>
[View(typeof(MessagingView))]
[Route("messaging")]
public partial class MessagingViewModel : ViewModel
{
    private readonly IMessengerService _bus;
    private readonly IApplicationMessenger _application;

    /// <summary>Creates the screen over both channels.</summary>
    /// <param name="bus">Channel of the screen.</param>
    /// <param name="application">Channel of the application.</param>
    public MessagingViewModel(IMessengerService bus, IApplicationMessenger application)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(application);

        _bus = bus;
        _application = application;

        // One screen answers another's question; requests between parts work the same way.
        _bus.Respond<Ask, string>(request => Strings.Format("L2013", request.Question));
    }

    /// <summary>What arrived, newest last.</summary>
    public ObservableCollection<string> Received { get; } = [];

    /// <summary>Line above the log.</summary>
    [Observable]
    public partial string? Status { get; set; }

    /// <summary>Publishes to the channel of the screen; the handler below is called right away.</summary>
    [Command]
    private void SendPing() => _bus.Publish(new Ping(DateTimeOffset.Now));

    /// <summary>Publishes to the channel of the application, which outlives this screen.</summary>
    [Command]
    private async Task BroadcastAsync(CancellationToken cancellationToken)
    {
        await _application.PublishAsync(new Notice(Strings.Format("L2014", DateTimeOffset.Now)), cancellationToken)
          .ConfigureAwait(true);

        Status = Strings.Get("L0147");
    }

    /// <summary>Asks and waits for the answer of the responder.</summary>
    [Command]
    private async Task AskAsync(CancellationToken cancellationToken)
    {
        var answer = await _bus.RequestAsync<Ask, string>(new Ask(Strings.Get("L0327")), cancellationToken).ConfigureAwait(true);

        Add(answer);
        Status = Strings.Get("L0163");
    }

    /// <summary>Handler of the screen channel: the attribute subscribes it when the screen is created.</summary>
    [MessageHandler]
    private void OnPing(Ping message) => Add(Strings.Format("L2015", message.At));

    /// <summary>Handler of the application channel: one message reaches every screen that listens.</summary>
    [MessageHandler(Scope = MessageScope.Application)]
    private void OnNotice(Notice notice) => Add(notice.Text);

    private void Add(string line)
    {
        Received.Add(line);

        while (Received.Count > 8)
        {
            Received.RemoveAt(0);
        }
    }
}
