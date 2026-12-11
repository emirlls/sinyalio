using System;
using Sinyalio.Enums;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Signals;

/// <summary>
/// A report's membership in a signal. Never loaded with the signal; <c>SignalLinkManager</c> keeps them. A link is
/// switched off rather than deleted, so moves stay traceable.
/// </summary>
public class SignalReport : Entity<Guid>
{
    public Guid SignalId { get; private set; }

    public Guid ReportId { get; private set; }

    public SignalLinkType LinkType { get; private set; }

    public double? MatchScore { get; private set; }

    public Guid? LinkedBy { get; private set; }

    public DateTime LinkedAt { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime? UnlinkedAt { get; private set; }

    protected SignalReport()
    {
    }

    public SignalReport(Guid id, Guid signalId, Guid reportId, SignalLinkType linkType, double? matchScore, Guid? linkedBy,
        DateTime linkedAt)
        : base(id)
    {
        SignalId = signalId;
        ReportId = reportId;
        LinkType = linkType;
        MatchScore = matchScore;
        LinkedBy = linkedBy;
        LinkedAt = linkedAt;
        IsActive = true;
    }

    public void Deactivate(DateTime now)
    {
        IsActive = false;
        UnlinkedAt = now;
    }
}
