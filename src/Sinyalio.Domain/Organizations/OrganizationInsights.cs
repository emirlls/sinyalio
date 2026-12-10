using System;
using System.Collections.Generic;
using System.Linq;
using Sinyalio.Enums;

namespace Sinyalio.Organizations;

/// <summary>A signal as insight sees it; the contributors are only counted, never returned.</summary>
public sealed record InsightSignal(Guid SignalId, Guid CategoryId, SignalStatus Status, DateTime FirstObservedAt,
    IReadOnlyCollection<Guid> Contributors);

/// <summary>A number of signals, or nothing when too few people stand behind them to show it safely.</summary>
public sealed record InsightCell(int? SignalCount)
{
    public bool Suppressed => SignalCount is null;
}

public sealed record CategoryInsight(Guid CategoryId, InsightCell Cell);

public sealed record InsightSummary(InsightCell Total, InsightCell Open, InsightCell NewThisWeek, InsightCell LongRunning,
    InsightCell Resolved, IReadOnlyList<CategoryInsight> ByCategory);

public sealed record CategoryTrend(Guid CategoryId, IReadOnlyList<InsightCell> Cells);

/// <param name="Weeks">The Monday (UTC) each column starts on, oldest first.</param>
public sealed record InsightTrend(IReadOnlyList<DateTime> Weeks, IReadOnlyList<CategoryTrend> Series);
