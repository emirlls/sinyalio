using System;
using System.Collections.Generic;
using System.Linq;
using Sinyalio.Enums;
using Sinyalio.Repositories.Platform;

namespace Sinyalio.Services.Platform;

/// <summary>The dashboard's time buckets: the last 7 or 30 days, or the last 12 calendar months (UTC), current last.</summary>
public sealed class DashboardBuckets
{
    private readonly bool _monthly;

    private DashboardBuckets(IReadOnlyList<DateTime> starts, DateTime to, bool monthly)
    {
        Starts = starts;
        To = to;
        _monthly = monthly;
    }

    public IReadOnlyList<DateTime> Starts { get; }

    public DateTime From => Starts[0];

    /// <summary>Exclusive end: the start of tomorrow, or of next month.</summary>
    public DateTime To { get; }

    public static DashboardBuckets For(DashboardPeriod period, DateTime now)
    {
        var today = DateTime.SpecifyKind(now.ToUniversalTime().Date, DateTimeKind.Utc);
        if (period == DashboardPeriod.Year)
        {
            var month = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            return new DashboardBuckets(Enumerable.Range(0, 12).Select(i => month.AddMonths(i - 11)).ToList(), month.AddMonths(1), true);
        }

        var days = period == DashboardPeriod.Month ? 30 : 7;
        return new DashboardBuckets(Enumerable.Range(0, days).Select(i => today.AddDays(i - days + 1)).ToList(), today.AddDays(1), false);
    }

    /// <summary>The count of the bucket starting at <paramref name="start"/>.</summary>
    public int Sum(IEnumerable<DayCount> days, DateTime start)
    {
        var end = _monthly ? start.AddMonths(1) : start.AddDays(1);
        return days.Where(d => d.Day >= start && d.Day < end).Sum(d => d.Count);
    }
}
