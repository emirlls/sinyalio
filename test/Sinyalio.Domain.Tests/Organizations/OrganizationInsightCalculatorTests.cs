using System;
using System.Linq;
using Shouldly;
using Sinyalio.Enums;
using Sinyalio.Organizations;
using Xunit;

namespace Sinyalio.Domain.Tests.Organizations;

public class OrganizationInsightCalculatorTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc); // a Thursday
    private static readonly Guid Lighting = Guid.NewGuid();
    private static readonly Guid Roads = Guid.NewGuid();
    private readonly OrganizationInsightCalculator _calculator = new(minGroupSize: 5);

    private static InsightSignal Signal(Guid category, int daysAgo, SignalStatus status, params Guid[] contributors) =>
        new(Guid.NewGuid(), category, status, Now.AddDays(-daysAgo), contributors);

    private static Guid[] People(int count) => Enumerable.Range(0, count).Select(_ => Guid.NewGuid()).ToArray();

    [Fact]
    public void A_cell_with_fewer_distinct_contributors_than_the_minimum_is_suppressed()
    {
        var shared = People(4);
        // Two signals, but the same four people: still fewer than five.
        var cell = _calculator.Cell([Signal(Lighting, 1, SignalStatus.Active, shared), Signal(Lighting, 2, SignalStatus.Active, shared)]);

        cell.Suppressed.ShouldBeTrue();
        cell.SignalCount.ShouldBeNull();
    }

    [Fact]
    public void A_cell_with_enough_distinct_contributors_shows_its_signal_count()
    {
        var cell = _calculator.Cell([Signal(Lighting, 1, SignalStatus.Active, People(3)), Signal(Lighting, 2, SignalStatus.Active, People(2))]);

        cell.SignalCount.ShouldBe(2);
    }

    [Fact]
    public void The_summary_counts_open_new_long_running_and_resolved_signals()
    {
        var signals = new[]
        {
            Signal(Lighting, 2, SignalStatus.Active, People(5)),
            Signal(Lighting, 40, SignalStatus.Emerging, People(5)),
            Signal(Roads, 10, SignalStatus.Resolved, People(5)),
            Signal(Roads, 50, SignalStatus.Archived, People(5))
        };

        var summary = _calculator.Summarize(signals, Now);

        (summary.Total.SignalCount, summary.Open.SignalCount, summary.NewThisWeek.SignalCount).ShouldBe((4, 2, 1));
        (summary.LongRunning.SignalCount, summary.Resolved.SignalCount).ShouldBe((1, 1));
        summary.ByCategory.Single(c => c.CategoryId == Roads).Cell.SignalCount.ShouldBe(2);
    }

    [Fact]
    public void The_trend_buckets_signals_by_the_monday_of_their_first_week_and_suppresses_small_weeks()
    {
        var signals = new[]
        {
            Signal(Lighting, 0, SignalStatus.Active, People(5)), // this week (Monday 7 December)
            Signal(Lighting, 3, SignalStatus.Active, People(5)), // Monday 7 December too
            Signal(Lighting, 8, SignalStatus.Active, People(2)) // the week before, too few people
        };

        var trend = _calculator.Trend(signals, Now, weeks: 3);

        trend.Weeks.ShouldBe([new DateTime(2026, 11, 23), new DateTime(2026, 11, 30), new DateTime(2026, 12, 7)]);
        var lighting = trend.Series.Single();
        lighting.CategoryId.ShouldBe(Lighting);
        lighting.Cells.Select(c => c.SignalCount).ShouldBe([0, null, 2]);
    }
}
