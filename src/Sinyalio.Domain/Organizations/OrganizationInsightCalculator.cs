using System;
using System.Collections.Generic;
using System.Linq;
using Sinyalio.Enums;

namespace Sinyalio.Organizations;

/// <summary>
/// Turns the signals in an organization's scope into aggregates that cannot single anyone out: a group of signals
/// behind which fewer than <c>minGroupSize</c> distinct people stand is shown as suppressed (product spec §13.4).
/// </summary>
public class OrganizationInsightCalculator
{
    public const int LongRunningDays = 30;
    private const int NewDays = 7;
    private static readonly SignalStatus[] OpenStatuses =
        [SignalStatus.Emerging, SignalStatus.Active, SignalStatus.Stabilizing, SignalStatus.Monitoring];

    private readonly int _minGroupSize;

    public OrganizationInsightCalculator(int minGroupSize)
    {
        _minGroupSize = minGroupSize;
    }

    public InsightCell Cell(IReadOnlyCollection<InsightSignal> signals)
    {
        if (signals.Count == 0)
        {
            return new InsightCell(0);
        }

        var people = signals.SelectMany(s => s.Contributors).Distinct().Count();
        return new InsightCell(people >= _minGroupSize ? signals.Count : null);
    }

    public InsightSummary Summarize(IReadOnlyCollection<InsightSignal> signals, DateTime now)
    {
        var open = signals.Where(s => OpenStatuses.Contains(s.Status)).ToList();
        return new InsightSummary(
            Cell(signals),
            Cell(open),
            Cell(signals.Where(s => s.FirstObservedAt >= now.AddDays(-NewDays)).ToList()),
            Cell(open.Where(s => s.FirstObservedAt <= now.AddDays(-LongRunningDays)).ToList()),
            Cell(signals.Where(s => s.Status == SignalStatus.Resolved).ToList()),
            signals.GroupBy(s => s.CategoryId).Select(g => new CategoryInsight(g.Key, Cell(g.ToList()))).ToList());
    }

    public InsightTrend Trend(IReadOnlyCollection<InsightSignal> signals, DateTime now, int weeks)
    {
        var current = WeekStart(now);
        var columns = Enumerable.Range(0, weeks).Select(i => current.AddDays(-7 * (weeks - 1 - i))).ToList();
        var inRange = signals.Where(s => WeekStart(s.FirstObservedAt) >= columns[0]).ToList();
        var series = inRange
            .GroupBy(s => s.CategoryId)
            .Select(g => new CategoryTrend(g.Key, columns
                .Select(week => Cell(g.Where(s => WeekStart(s.FirstObservedAt) == week).ToList()))
                .ToList()))
            .ToList();
        return new InsightTrend(columns, series);
    }

    /// <summary>The Monday (UTC, midnight) of the week the moment falls in.</summary>
    public static DateTime WeekStart(DateTime moment)
    {
        var date = moment.Date;
        var sinceMonday = ((int)date.DayOfWeek + 6) % 7;
        return DateTime.SpecifyKind(date.AddDays(-sinceMonday), DateTimeKind.Unspecified);
    }
}
