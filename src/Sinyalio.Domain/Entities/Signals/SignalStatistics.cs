using System;
using NetTopologySuite.Geometries;

namespace Sinyalio.Entities.Signals;

/// <summary>A signal's counters, rebuilt from its active reports and the people's confirmations.</summary>
/// <param name="ContributorCount">Independent people still affected: report owners and supporting confirmers, less those who said it is resolved.</param>
/// <param name="ConfirmationCount">"Ben de yaşıyorum" and "Sorun devam ediyor" answers.</param>
/// <param name="ResolvedVoteCount">"Sorun düzeldi" answers.</param>
/// <param name="Center">Built from the reports' public points only.</param>
/// <param name="AreaId">The area of the earliest report.</param>
public sealed record SignalStatistics(
    int ReportCount,
    int ContributorCount,
    int ConfirmationCount,
    int ResolvedVoteCount,
    DateTime? FirstObservedAt,
    DateTime? LastObservedAt,
    Point? Center,
    Guid? AreaId)
{
    public static SignalStatistics Empty { get; } = new(0, 0, 0, 0, null, null, null, null);
}
