using System;
using System.Linq;
using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Events.Signals;
using Sinyalio.Managers.Signals;
using Xunit;

namespace Sinyalio.Signals;

public class SignalTests
{
    private static readonly SignalOptions Options = new() { ActiveContributorThreshold = 3, ResolvedVoteThreshold = 3 };
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly GeometryFactory Geometry = new(new PrecisionModel(), 4326);
    private static readonly Point Here = Geometry.CreatePoint(new Coordinate(30.52, 39.78));
    private static readonly Guid Area = Guid.NewGuid();

    private static Signal NewSignal() => new(Guid.NewGuid(), "Sokak lambası yanmıyor", Guid.NewGuid(), Here, Area, Now.AddDays(-2));

    private static SignalStatistics Stats(int reports, int contributors, int confirmations = 0, int resolvedVotes = 0) =>
        new(reports, contributors, confirmations, resolvedVotes, Now.AddDays(-3), Now.AddDays(-1),
            Geometry.CreatePoint(new Coordinate(30.53, 39.79)), Guid.NewGuid());

    private static SignalStatus[] StatusEvents(Signal signal) =>
        signal.GetLocalEvents().Select(e => e.EventData).OfType<SignalStatusChangedEvent>().Select(e => e.Status).ToArray();

    [Fact]
    public void A_new_signal_waits_for_its_first_report()
    {
        var signal = NewSignal();

        (signal.IsPublished, signal.ReportCount, signal.Status, signal.InstitutionStatus)
            .ShouldBe((false, 0, SignalStatus.Emerging, InstitutionStatus.None));
    }

    [Fact]
    public void Apply_publishes_and_counts()
    {
        var signal = NewSignal();
        var stats = Stats(2, 2);

        signal.Apply(stats, Options, Now);

        signal.IsPublished.ShouldBeTrue();
        (signal.ReportCount, signal.ContributorCount).ShouldBe((2, 2));
        (signal.FirstObservedAt, signal.LastObservedAt).ShouldBe((stats.FirstObservedAt!.Value, stats.LastObservedAt!.Value));
        (signal.Center, signal.AreaId, signal.LastCalculatedAt).ShouldBe((stats.Center!, stats.AreaId!.Value, Now));
    }

    [Fact]
    public void Signal_becomes_active_at_the_contributor_threshold()
    {
        var signal = NewSignal();

        signal.Apply(Stats(2, 2), Options, Now);
        signal.Status.ShouldBe(SignalStatus.Emerging);
        signal.Apply(Stats(5, 3), Options, Now);
        signal.Status.ShouldBe(SignalStatus.Active);
        signal.Apply(Stats(4, 2), Options, Now);
        signal.Status.ShouldBe(SignalStatus.Emerging);
    }

    [Fact]
    public void A_status_set_by_hand_is_kept()
    {
        var signal = NewSignal();
        typeof(Signal).GetProperty(nameof(Signal.Status))!.SetValue(signal, SignalStatus.Monitoring);

        signal.Apply(Stats(5, 5, resolvedVotes: 9), Options, Now);

        signal.Status.ShouldBe(SignalStatus.Monitoring);
    }

    [Fact]
    public void Apply_keeps_the_confirmation_counts()
    {
        var signal = NewSignal();

        signal.Apply(Stats(2, 3, confirmations: 2, resolvedVotes: 1), Options, Now);

        (signal.ConfirmationCount, signal.ResolvedVoteCount).ShouldBe((2, 1));
    }

    [Fact]
    public void Becoming_active_raises_a_status_change()
    {
        var signal = NewSignal();
        signal.Apply(Stats(1, 1), Options, Now);
        StatusEvents(signal).ShouldBeEmpty();

        signal.Apply(Stats(3, 3), Options, Now);

        StatusEvents(signal).ShouldBe([SignalStatus.Active]);
    }

    [Fact]
    public void Enough_resolved_votes_outnumbering_contributors_resolve_the_signal()
    {
        var signal = NewSignal();
        signal.Apply(Stats(4, 4), Options, Now);

        signal.Apply(Stats(4, 4, resolvedVotes: 5), Options, Now);

        signal.Status.ShouldBe(SignalStatus.Resolved);
        StatusEvents(signal).ShouldBe([SignalStatus.Active, SignalStatus.Resolved]);
    }

    [Fact]
    public void A_resolved_signal_reopens_when_people_report_it_again()
    {
        var signal = NewSignal();
        signal.Apply(Stats(4, 4, resolvedVotes: 5), Options, Now);
        signal.Status.ShouldBe(SignalStatus.Resolved);

        signal.Apply(Stats(6, 5, resolvedVotes: 4), Options, Now);

        signal.Status.ShouldBe(SignalStatus.Active);
    }

    [Fact]
    public void Two_resolved_votes_are_not_enough()
    {
        var signal = NewSignal();

        signal.Apply(Stats(1, 1, resolvedVotes: 2), Options, Now);

        signal.Status.ShouldBe(SignalStatus.Emerging);
    }

    [Fact]
    public void No_reports_unpublishes_and_keeps_the_place()
    {
        var signal = NewSignal();
        signal.Apply(Stats(1, 1), Options, Now);
        var center = signal.Center;

        signal.Apply(SignalStatistics.Empty, Options, Now);

        (signal.IsPublished, signal.ReportCount, signal.ContributorCount).ShouldBe((false, 0, 0));
        signal.Center.ShouldBe(center);
    }

    [Fact]
    public void A_link_is_switched_off_once()
    {
        var link = new SignalReport(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), SignalLinkType.Manual, null, Guid.NewGuid(), Now);

        link.Deactivate(Now.AddHours(1));

        (link.IsActive, link.UnlinkedAt).ShouldBe((false, Now.AddHours(1)));
    }
}
