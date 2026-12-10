using System;
using NetTopologySuite.Geometries;
using Shouldly;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Xunit;

namespace Sinyalio.Signals;

public class SignalTests
{
    private const int Threshold = 3;
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    private static readonly GeometryFactory Geometry = new(new PrecisionModel(), 4326);
    private static readonly Point Here = Geometry.CreatePoint(new Coordinate(30.52, 39.78));
    private static readonly Guid Area = Guid.NewGuid();

    private static Signal NewSignal() => new(Guid.NewGuid(), "Sokak lambası yanmıyor", Guid.NewGuid(), Here, Area, Now.AddDays(-2));

    private static SignalStatistics Stats(int reports, int contributors) =>
        new(reports, contributors, Now.AddDays(-3), Now.AddDays(-1), Geometry.CreatePoint(new Coordinate(30.53, 39.79)), Guid.NewGuid());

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

        signal.Apply(stats, Threshold, Now);

        signal.IsPublished.ShouldBeTrue();
        (signal.ReportCount, signal.ContributorCount).ShouldBe((2, 2));
        (signal.FirstObservedAt, signal.LastObservedAt).ShouldBe((stats.FirstObservedAt!.Value, stats.LastObservedAt!.Value));
        (signal.Center, signal.AreaId, signal.LastCalculatedAt).ShouldBe((stats.Center!, stats.AreaId!.Value, Now));
    }

    [Fact]
    public void Signal_becomes_active_at_the_contributor_threshold()
    {
        var signal = NewSignal();

        signal.Apply(Stats(2, 2), Threshold, Now);
        signal.Status.ShouldBe(SignalStatus.Emerging);
        signal.Apply(Stats(5, 3), Threshold, Now);
        signal.Status.ShouldBe(SignalStatus.Active);
        signal.Apply(Stats(4, 2), Threshold, Now);
        signal.Status.ShouldBe(SignalStatus.Emerging);
    }

    [Fact]
    public void A_status_set_by_hand_is_kept()
    {
        var signal = NewSignal();
        typeof(Signal).GetProperty(nameof(Signal.Status))!.SetValue(signal, SignalStatus.Resolved);

        signal.Apply(Stats(5, 5), Threshold, Now);

        signal.Status.ShouldBe(SignalStatus.Resolved);
    }

    [Fact]
    public void No_reports_unpublishes_and_keeps_the_place()
    {
        var signal = NewSignal();
        signal.Apply(Stats(1, 1), Threshold, Now);
        var center = signal.Center;

        signal.Apply(SignalStatistics.Empty, Threshold, Now);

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
