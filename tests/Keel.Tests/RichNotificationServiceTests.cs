using Keel.Notifications;

namespace Keel.Tests;

/// <summary>
/// The portable half of the rich notification package: what reaches the system, which identifier it reaches it
/// under and how a cancellation finds it again. The presenter records the calls instead of drawing them, since
/// the shade of Android cannot exist on a plain test host.
/// </summary>
public class RichNotificationServiceTests
{
    [Fact]
    public async Task ShowAsync_CreatesTheChannelOnceAndReusesIt()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.1"));
        await service.ShowAsync(Simple("chat.2"));

        Assert.Single(presenter.Created);
        Assert.Equal("chat", presenter.Created[0].Id);
        Assert.Equal(2, presenter.Shown.Count);
    }

    [Fact]
    public async Task ShowAsync_NeverLowersAChannelTheSystemAlreadyHas()
    {
        var presenter = new RecordingPresenter();
        presenter.AddChannel("chat", RichNotificationImportance.Maximum);
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.1"));

        Assert.Empty(presenter.Created);
        Assert.Single(presenter.Shown);
    }

    [Fact]
    public async Task ShowAsync_RaisesTheImportanceOfAnExistingChannel()
    {
        var presenter = new RecordingPresenter();
        presenter.AddChannel("chat", RichNotificationImportance.Low);
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.1", importance: RichNotificationImportance.High));

        Assert.Single(presenter.Created);
        Assert.Equal(RichNotificationImportance.High, presenter.Created[0].Importance);
    }

    [Fact]
    public async Task ShowAsync_UsesTheStableIdentifierOfTheNotification()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.42"));

        Assert.Equal(NotificationIds.Stable("chat.42"), presenter.Shown.Single().Id);
        Assert.Equal("chat.42", presenter.Shown.Single().Plan.Id);
    }

    [Fact]
    public async Task ShowAsync_RejectsAMissingNotification()
    {
        var service = new RichNotificationService(new RecordingPresenter());

        await Assert.ThrowsAsync<ArgumentNullException>(
          () => service.ShowAsync(null!));
    }

    [Fact]
    public async Task ShowAsync_OfACancelledCallLeavesEverythingAlone()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await service.ShowAsync(Simple("chat.42"), source.Token);

        Assert.Empty(presenter.Created);
        Assert.Empty(presenter.Shown);
    }

    [Fact]
    public async Task CancelAsync_FindsTheNotificationTheSameWayShowAsyncDid()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.42"));
        await service.CancelAsync("chat.42");

        Assert.Equal(presenter.Shown.Single().Id, presenter.Cancelled.Single());
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CancelAsync_RejectsABlankIdentifier(string id)
    {
        var service = new RichNotificationService(new RecordingPresenter());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CancelAsync(id));
    }

    [Fact]
    public async Task CancelAsync_OfACancelledCallDoesNotReachTheSystem()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await service.CancelAsync("chat.42", source.Token);

        Assert.Empty(presenter.Cancelled);
    }

    [Fact]
    public async Task CancelAllAsync_RemovesEverythingShownByTheApplication()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);

        await service.ShowAsync(Simple("chat.1"));
        await service.ShowAsync(Simple("chat.2"));
        await service.CancelAllAsync();

        Assert.Equal(1, presenter.CancelledAll);
    }

    [Fact]
    public async Task CancelAllAsync_OfACancelledCallDoesNotReachTheSystem()
    {
        var presenter = new RecordingPresenter();
        var service = new RichNotificationService(presenter);
        using var source = new CancellationTokenSource();
        await source.CancelAsync();

        await service.CancelAllAsync(source.Token);

        Assert.Equal(0, presenter.CancelledAll);
    }

    [Fact]
    public void ActionInvoked_ReachesTheSubscriber()
    {
        var service = new RichNotificationService(new RecordingPresenter());
        RichNotificationActionEvent? received = null;
        service.ActionInvoked += (_, args) => received = args;

        var raised = new RichNotificationActionEvent("chat.42", "open", "action-payload", "chat/42");
        service.RaiseAction(raised);

        Assert.Same(raised, received);
    }

    [Fact]
    public void ActionInvoked_KeepsATapThatArrivedBeforeAnyoneSubscribed()
    {
        var service = new RichNotificationService(new RecordingPresenter());
        var tap = new RichNotificationActionEvent("chat.42", "open", "action-payload", "chat/42");

        service.RaiseAction(tap);

        RichNotificationActionEvent? received = null;
        service.ActionInvoked += (_, args) => received = args;

        Assert.Same(tap, received);
    }

    [Fact]
    public void ActionInvoked_HandsTheKeptTapToTheFirstSubscriberOnce()
    {
        var service = new RichNotificationService(new RecordingPresenter());
        service.RaiseAction(new RichNotificationActionEvent("chat.42", "open"));
        var first = 0;
        var second = 0;

        service.ActionInvoked += (_, _) => first++;
        service.ActionInvoked += (_, _) => second++;

        Assert.Equal(1, first);
        Assert.Equal(0, second);
    }

    [Fact]
    public void ActionInvoked_DoesNotRepeatATapThatFoundASubscriber()
    {
        var service = new RichNotificationService(new RecordingPresenter());
        var received = 0;
        service.ActionInvoked += (_, _) => received++;

        service.RaiseAction(new RichNotificationActionEvent("chat.42", "open"));
        service.ActionInvoked += (_, _) => received += 10;

        Assert.Equal(1, received);
    }

    [Fact]
    public void ReplyReceived_ReachesTheSubscriber()
    {
        var service = new RichNotificationService(new RecordingPresenter());
        RichNotificationReplyEvent? received = null;
        service.ReplyReceived += (_, args) => received = args;

        var raised = new RichNotificationReplyEvent("chat.42", "chat-reply", "On my way", "chat/42");
        service.RaiseReply(raised);

        Assert.Same(raised, received);
        Assert.Equal("On my way", received?.Text);
    }

    [Fact]
    public void Stable_AnswersTheSameNumberForTheSameIdentifier()
    {
        Assert.Equal(NotificationIds.Stable("chat.42"), NotificationIds.Stable("chat.42"));
    }

    [Fact]
    public void Stable_AnswersTheNumberOfTheCore()
    {
        // The algorithm is the FNV-1a of AndroidNotificationService: the numbers are pinned here, because a
        // cancellation only finds a notification of a previous run while the two agree.
        Assert.Equal(693472633, NotificationIds.Stable("chat.42"));
        Assert.Equal(1012663644, NotificationIds.Stable("upload"));
    }

    [Fact]
    public void Stable_DiffersForDifferentIdentifiers()
    {
        Assert.NotEqual(NotificationIds.Stable("chat.42"), NotificationIds.Stable("chat.43"));
    }

    [Fact]
    public void Stable_IsNeverNegative()
    {
        var ids = new[] { string.Empty, "chat.42", "upload", "тема", "a" };

        Assert.All(ids, id => Assert.InRange(NotificationIds.Stable(id), 0, int.MaxValue));
    }

    [Fact]
    public void Route_KeepsTheExtrasTheCoreReads()
    {
        // AndroidNotificationService reads these two names when the activity forwards a tap; the rich port
        // writes the same ones, which is what makes the navigation one for both ports.
        Assert.Equal("keel.notification.id", NotificationRoute.Id);
        Assert.Equal("keel.notification.payload", NotificationRoute.Payload);
    }

    private static RichNotification Simple(
      string id,
      RichNotificationImportance importance = RichNotificationImportance.Default) =>
      new(id, new RichNotificationChannel("chat", "Chat", Importance: importance), "Ann", Text: "Are you there?");
}

/// <summary>
/// The presenter of the tests: it records what the service asked the system for, so the order of the calls and
/// the identifiers can be checked on a plain host.
/// </summary>
internal sealed class RecordingPresenter : IRichNotificationPresenter
{
    private readonly Dictionary<string, RichNotificationImportance> _channels = new(StringComparer.Ordinal);

    internal List<RichNotificationChannel> Created { get; } = [];

    internal List<(int Id, RichNotificationPlan Plan)> Shown { get; } = [];

    internal List<int> Cancelled { get; } = [];

    internal int CancelledAll { get; private set; }

    internal void AddChannel(string id, RichNotificationImportance importance) => _channels[id] = importance;

    public RichNotificationImportance? ImportanceOf(string channelId) =>
      _channels.TryGetValue(channelId, out var importance) ? importance : null;

    public void CreateChannel(RichNotificationChannel channel, RichNotificationImportance importance)
    {
        Created.Add(channel);
        _channels[channel.Id] = importance;
    }

    public void Show(int id, RichNotificationPlan plan) => Shown.Add((id, plan));

    public void Cancel(int id) => Cancelled.Add(id);

    public void CancelAll() => CancelledAll++;
}
