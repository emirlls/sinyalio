using System;
using Shouldly;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Xunit;

namespace Sinyalio.LiveUpdates;

public class LiveEventHubTests
{
    private static LiveEventDto Event() => new(Guid.NewGuid(), NotificationType.ReportApproved, Guid.NewGuid(), "Başlık", null, null);

    [Fact]
    public void Publish_reaches_only_the_users_connections()
    {
        var hub = new LiveEventHub();
        var me = Guid.NewGuid();
        using var mine = hub.Subscribe(me);
        using var theirs = hub.Subscribe(Guid.NewGuid());
        var sent = Event();

        hub.Publish(me, sent);

        mine.Reader.TryRead(out var received).ShouldBeTrue();
        received.ShouldBe(sent);
        theirs.Reader.TryRead(out _).ShouldBeFalse();
    }

    [Fact]
    public void A_connection_over_the_limit_closes_the_oldest()
    {
        var hub = new LiveEventHub();
        var me = Guid.NewGuid();
        var oldest = hub.Subscribe(me);
        for (var i = 0; i < LiveUpdateConstants.MaxConnectionsPerUser; i++)
        {
            hub.Subscribe(me);
        }

        oldest.Reader.Completion.IsCompleted.ShouldBeTrue();
    }

    [Fact]
    public void A_closed_connection_gets_nothing_more()
    {
        var hub = new LiveEventHub();
        var me = Guid.NewGuid();
        var subscription = hub.Subscribe(me);

        subscription.Dispose();
        hub.Publish(me, Event());

        subscription.Reader.TryRead(out _).ShouldBeFalse();
    }
}
