using Keel.Notifications;

namespace Keel.Tests;

/// <summary>
/// The model of a rich notification becomes a plan before anything reaches Android: the fields are kept, the
/// buttons are cut to the limit of the platform, the reply takes one of the places and the channel is never
/// lowered after the user has seen it.
/// </summary>
public class RichNotificationMappingTests
{
    [Fact]
    public void Create_KeepsEveryFieldOfTheModel()
    {
        var avatar = new byte[] { 1, 2, 3 };
        var personAvatar = new byte[] { 4, 5 };
        var actionIcon = new byte[] { 6 };
        var notification = new RichNotification(
          "chat.42",
          new RichNotificationChannel("chat", "Chat", "Messages of the team", RichNotificationImportance.High),
          "Ann",
          Text: "Are you there?",
          SubText: "2 messages",
          Avatar: avatar,
          GroupKey: "chat",
          Person: new RichNotificationPerson("Ann", personAvatar),
          Actions: [new RichNotificationAction("reply", "Reply", actionIcon, "action-payload")],
          ReplyAction: new RichNotificationReply("chat-reply", "Reply"),
          FullScreenIntent: true,
          Progress: new RichNotificationProgress(10, 4),
          OnlyAlertOnce: true,
          TimeoutAfter: TimeSpan.FromMinutes(5),
          Payload: "chat/42");

        var plan = RichNotificationPlan.Create(notification);

        Assert.Equal("chat.42", plan.Id);
        Assert.Same(notification.Channel, plan.Channel);
        Assert.Equal("Ann", plan.Title);
        Assert.Equal("Are you there?", plan.Text);
        Assert.Equal("2 messages", plan.SubText);
        Assert.Same(avatar, plan.Avatar);
        Assert.Equal("chat", plan.GroupKey);
        Assert.Equal("Ann", plan.Person?.Name);
        Assert.Same(personAvatar, plan.Person?.Avatar);
        Assert.Equal("action-payload", plan.Actions.Single().Payload);
        Assert.Same(actionIcon, plan.Actions.Single().Icon);
        Assert.Equal("chat-reply", plan.Reply?.Key);
        Assert.True(plan.FullScreenIntent);
        Assert.Equal(4, plan.Progress?.Current);
        Assert.True(plan.OnlyAlertOnce);
        Assert.Equal(TimeSpan.FromMinutes(5), plan.TimeoutAfter);
        Assert.Equal("chat/42", plan.Payload);
    }

    [Fact]
    public void Create_TurnsOnTheConversationLayoutForAPerson()
    {
        Assert.True(RichNotificationPlan.Create(Simple(person: new RichNotificationPerson("Ann"))).UsesMessagingStyle);
    }

    [Fact]
    public void Create_KeepsThePlainLayoutWithoutAPerson()
    {
        Assert.False(RichNotificationPlan.Create(Simple()).UsesMessagingStyle);
    }

    [Fact]
    public void Create_RejectsAMissingNotification()
    {
        Assert.Throws<ArgumentNullException>(() => RichNotificationPlan.Create(null!));
    }

    [Fact]
    public void Create_RejectsAMissingChannel()
    {
        var notification = new RichNotification("chat.42", null!, "Ann");

        Assert.Throws<ArgumentNullException>(() => RichNotificationPlan.Create(notification));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_RejectsABlankIdentifier(string id)
    {
        Assert.Throws<ArgumentException>(() => RichNotificationPlan.Create(Simple(id)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_RejectsABlankTitle(string title)
    {
        Assert.Throws<ArgumentException>(() => RichNotificationPlan.Create(Simple(title: title)));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_RejectsABlankChannelIdentifier(string id)
    {
        Assert.Throws<ArgumentException>(
          () => RichNotificationPlan.Create(new RichNotification("chat.42", new RichNotificationChannel(id, "Chat"), "Ann")));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_RejectsABlankChannelName(string name)
    {
        Assert.Throws<ArgumentException>(
          () => RichNotificationPlan.Create(new RichNotification("chat.42", new RichNotificationChannel("chat", name), "Ann")));
    }

    [Fact]
    public void Create_RejectsAnImportanceThatIsNotAMember()
    {
        var channel = new RichNotificationChannel("chat", "Chat", Importance: (RichNotificationImportance)42);

        Assert.Throws<ArgumentOutOfRangeException>(
          () => RichNotificationPlan.Create(new RichNotification("chat.42", channel, "Ann")));
    }

    [Fact]
    public void Create_CutsTheActionsToTheLimitOfThePlatform()
    {
        var actions = Enumerable.Range(1, 5)
          .Select(number => new RichNotificationAction("action-" + number, "Action " + number))
          .ToArray();

        var plan = RichNotificationPlan.Create(Simple(actions: actions));

        Assert.Equal(RichNotificationLimits.Actions, plan.Actions.Count);
        Assert.Equal(["action-1", "action-2", "action-3"], plan.Actions.Select(action => action.Id));
    }

    [Fact]
    public void Create_LeavesOnePlaceForTheReply()
    {
        var actions = Enumerable.Range(1, 3)
          .Select(number => new RichNotificationAction("action-" + number, "Action " + number))
          .ToArray();

        var plan = RichNotificationPlan.Create(
          Simple(actions: actions, reply: new RichNotificationReply("chat-reply", "Reply")));

        Assert.Equal(2, plan.Actions.Count);
        Assert.NotNull(plan.Reply);
    }

    [Fact]
    public void Create_KeepsTheActionsOfANotificationWithoutAReply()
    {
        var actions = Enumerable.Range(1, 3)
          .Select(number => new RichNotificationAction("action-" + number, "Action " + number))
          .ToArray();

        Assert.Equal(3, RichNotificationPlan.Create(Simple(actions: actions)).Actions.Count);
    }

    [Fact]
    public void Create_KeepsTheFirstActionOfARepeatedIdentifier()
    {
        var actions = new[]
        {
            new RichNotificationAction("open", "Open", Payload: "first"),
            new RichNotificationAction("open", "Open again", Payload: "second"),
            new RichNotificationAction("dismiss", "Dismiss"),
        };

        var plan = RichNotificationPlan.Create(Simple(actions: actions));

        Assert.Equal(["open", "dismiss"], plan.Actions.Select(action => action.Id));
        Assert.Equal("first", plan.Actions[0].Payload);
    }

    [Fact]
    public void Create_DoesNotLetARepeatedActionEatThePlaceOfAnother()
    {
        var actions = new[]
        {
            new RichNotificationAction("open", "Open"),
            new RichNotificationAction("open", "Open again"),
            new RichNotificationAction("mute", "Mute"),
            new RichNotificationAction("dismiss", "Dismiss"),
        };

        var plan = RichNotificationPlan.Create(Simple(actions: actions));

        Assert.Equal(["open", "mute", "dismiss"], plan.Actions.Select(action => action.Id));
    }

    [Theory]
    [InlineData("", "Reply")]
    [InlineData(" ", "Reply")]
    [InlineData("chat-reply", "")]
    public void Create_RejectsAnIncompleteReply(string key, string hint)
    {
        Assert.Throws<ArgumentException>(
          () => RichNotificationPlan.Create(Simple(reply: new RichNotificationReply(key, hint))));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void Create_RejectsABlankActionIdentifier(string id)
    {
        var actions = new[] { new RichNotificationAction(id, "Open") };

        Assert.Throws<ArgumentException>(() => RichNotificationPlan.Create(Simple(actions: actions)));
    }

    [Theory]
    [InlineData(12, 10)]
    [InlineData(-4, 0)]
    public void Create_ClampsTheProgressIntoTheBar(int current, int expected)
    {
        var plan = RichNotificationPlan.Create(Simple(progress: new RichNotificationProgress(10, current)));

        Assert.Equal(expected, plan.Progress?.Current);
        Assert.Equal(10, plan.Progress?.Max);
    }

    [Fact]
    public void Create_DropsTheValueOfAnIndeterminateBar()
    {
        var plan = RichNotificationPlan.Create(Simple(progress: new RichNotificationProgress(10, 7, Indeterminate: true)));

        Assert.True(plan.Progress?.Indeterminate);
        Assert.Equal(0, plan.Progress?.Current);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_RejectsAProgressBarWithoutAMaximum(int max)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
          () => RichNotificationPlan.Create(Simple(progress: new RichNotificationProgress(max, 0))));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_IgnoresANonPositiveTimeout(int seconds)
    {
        Assert.Null(RichNotificationPlan.Create(Simple(timeout: TimeSpan.FromSeconds(seconds))).TimeoutAfter);
    }

    [Fact]
    public void Create_KeepsAPositiveTimeout()
    {
        Assert.Equal(TimeSpan.FromSeconds(30), RichNotificationPlan.Create(Simple(timeout: TimeSpan.FromSeconds(30))).TimeoutAfter);
    }

    [Fact]
    public void Decide_CreatesAMissingChannel()
    {
        var plan = NotificationChannelPlan.Decide(null, RichNotificationImportance.Default);

        Assert.True(plan.Create);
        Assert.Equal(RichNotificationImportance.Default, plan.Importance);
    }

    [Fact]
    public void Decide_LeavesAChannelOfTheSameImportanceAlone()
    {
        var plan = NotificationChannelPlan.Decide(RichNotificationImportance.High, RichNotificationImportance.High);

        Assert.False(plan.Create);
        Assert.Equal(RichNotificationImportance.High, plan.Importance);
    }

    [Fact]
    public void Decide_NeverLowersAnExistingChannel()
    {
        var plan = NotificationChannelPlan.Decide(RichNotificationImportance.Maximum, RichNotificationImportance.Low);

        Assert.False(plan.Create);
        Assert.Equal(RichNotificationImportance.Maximum, plan.Importance);
    }

    [Fact]
    public void Decide_AsksAgainOnlyToRaiseTheImportance()
    {
        var plan = NotificationChannelPlan.Decide(RichNotificationImportance.Low, RichNotificationImportance.High);

        Assert.True(plan.Create);
        Assert.Equal(RichNotificationImportance.High, plan.Importance);
    }

    private static RichNotification Simple(
      string id = "chat.42",
      string title = "Ann",
      IReadOnlyList<RichNotificationAction>? actions = null,
      RichNotificationReply? reply = null,
      RichNotificationPerson? person = null,
      RichNotificationProgress? progress = null,
      TimeSpan? timeout = null) =>
      new(
        id,
        new RichNotificationChannel("chat", "Chat"),
        title,
        Text: "Are you there?",
        Person: person,
        Actions: actions,
        ReplyAction: reply,
        Progress: progress,
        TimeoutAfter: timeout);
}
