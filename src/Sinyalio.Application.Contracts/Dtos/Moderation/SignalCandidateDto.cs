using Sinyalio.Dtos.Signals;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A signal a report could join, with the reasons it was suggested (spec §7: explainable rules).</summary>
public class SignalCandidateDto : SignalSummaryDto
{
    /// <summary>From the report's exact place.</summary>
    public double DistanceMeters { get; set; }

    public int DaysSinceLastSeen { get; set; }

    /// <summary>Title similarity, 0 to 1.</summary>
    public double TextSimilarity { get; set; }

    /// <summary>Overall fit, 0 to 1.</summary>
    public double Score { get; set; }

    /// <summary>The best candidate, when it fits well enough to be proposed; the moderator still decides.</summary>
    public bool IsSuggested { get; set; }
}
