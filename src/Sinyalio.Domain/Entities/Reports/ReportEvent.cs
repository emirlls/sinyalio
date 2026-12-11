using System;
using Sinyalio.Enums;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Reports;

/// <summary>One step in a report's history; written once, never changed, and free of personal data.</summary>
public class ReportEvent : Entity<Guid>
{
    public Guid ReportId { get; private set; }

    public ReportEventType Type { get; private set; }

    public Guid? ActorId { get; private set; }

    public DateTime OccurredAt { get; private set; }

    protected ReportEvent()
    {
    }

    public ReportEvent(Guid id, Guid reportId, ReportEventType type, Guid? actorId, DateTime occurredAt)
        : base(id)
    {
        ReportId = reportId;
        Type = type;
        ActorId = actorId;
        OccurredAt = occurredAt;
    }
}
