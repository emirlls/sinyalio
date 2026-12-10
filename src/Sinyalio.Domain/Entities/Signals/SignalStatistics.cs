using System;
using NetTopologySuite.Geometries;

namespace Sinyalio.Entities.Signals;

/// <summary>A signal's counters, rebuilt from its active reports.</summary>
/// <param name="Center">Built from the reports' public points only.</param>
/// <param name="AreaId">The area of the earliest report.</param>
public sealed record SignalStatistics(
    int ReportCount,
    int ContributorCount,
    DateTime? FirstObservedAt,
    DateTime? LastObservedAt,
    Point? Center,
    Guid? AreaId)
{
    public static SignalStatistics Empty { get; } = new(0, 0, null, null, null, null);
}
