using System;
using System.Collections.Generic;
using FragmentManager.Services;

namespace FragmentManager.Tests;

public class MessageServiceTests
{
    [Fact]
    public void Publish_DeliversMessageToEverySubscriber()
    {
        using var messenger = new MessageService();
        var received = new List<int>();
        messenger.Subscribe<int>(received.Add);
        messenger.Subscribe<int>(value => received.Add(value * 2));

        messenger.Publish(21);

        Assert.Equal(new[] { 21, 42 }, received);
    }

    [Fact]
    public void Publish_WithoutSubscribers_DoesNothing()
    {
        using var messenger = new MessageService();

        var exception = Record.Exception(() => messenger.Publish("nobody listens"));

        Assert.Null(exception);
    }

    [Fact]
    public void Unsubscribe_StopsDelivery()
    {
        using var messenger = new MessageService();
        var received = new List<int>();
        Action<int> handler = received.Add;
        messenger.Subscribe(handler);
        messenger.Unsubscribe(handler);

        messenger.Publish(1);

        Assert.Empty(received);
    }

    [Fact]
    public void Publish_WhenHandlerUnsubscribesDuringPublish_DoesNotThrow()
    {
        using var messenger = new MessageService();
        Action<int> second = _ => { };
        messenger.Subscribe<int>(_ => messenger.Unsubscribe(second));
        messenger.Subscribe(second);

        var exception = Record.Exception(() => messenger.Publish(1));

        Assert.Null(exception);
    }

    [Fact]
    public void Publish_WhenHandlerUnsubscribesItself_KeepsOtherSubscribersWorking()
    {
        using var messenger = new MessageService();
        var received = new List<int>();
        Action<int> selfRemoving = null!;
        selfRemoving = value =>
        {
            received.Add(value);
            messenger.Unsubscribe(selfRemoving);
        };
        messenger.Subscribe(selfRemoving);
        messenger.Subscribe<int>(received.Add);

        messenger.Publish(1);
        messenger.Publish(2);

        Assert.Equal(new[] { 1, 1, 2 }, received);
    }

    [Fact]
    public void Publish_WhenHandlerThrows_StillRunsTheOthers_AndAggregatesErrors()
    {
        using var messenger = new MessageService();
        var reached = 0;
        messenger.Subscribe<int>(_ => throw new InvalidOperationException("boom"));
        messenger.Subscribe<int>(_ => reached++);

        var exception = Assert.Throws<AggregateException>(() => messenger.Publish(1));

        Assert.Single(exception.InnerExceptions);
        Assert.IsType<InvalidOperationException>(exception.InnerExceptions[0]);
        Assert.Equal(1, reached);
    }

    [Fact]
    public void Subscribe_WithNullHandler_Throws()
    {
        using var messenger = new MessageService();

        Assert.Throws<ArgumentNullException>(() => messenger.Subscribe<int>(null!));
        Assert.Throws<ArgumentNullException>(() => messenger.Unsubscribe<int>(null!));
    }

    [Fact]
    public void Publish_AfterDispose_DoesNothing()
    {
        var messenger = new MessageService();
        var received = 0;
        messenger.Subscribe<int>(_ => received++);
        messenger.Dispose();

        messenger.Publish(1);

        Assert.Equal(0, received);
    }
}
