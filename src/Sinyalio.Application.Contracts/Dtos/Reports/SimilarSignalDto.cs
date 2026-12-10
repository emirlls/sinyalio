using Sinyalio.Dtos.Signals;

namespace Sinyalio.Dtos.Reports;

/// <summary>A published signal a person's report may already be part of (spec §5.2: "Bu sorun zaten bildirildi mi?").</summary>
public class SimilarSignalDto : SignalSummaryDto
{
    /// <summary>Rounded to 50 m: enough to recognise the place, without a precise measurement.</summary>
    public double DistanceMeters { get; set; }
}
