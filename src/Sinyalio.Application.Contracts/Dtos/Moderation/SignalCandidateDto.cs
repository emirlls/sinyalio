using Sinyalio.Dtos.Signals;

namespace Sinyalio.Dtos.Moderation;

/// <summary>A signal a report could join, with how far it is from the report's exact place.</summary>
public class SignalCandidateDto : SignalSummaryDto
{
    public double DistanceMeters { get; set; }
}
