using System;
using Sinyalio.Enums;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Signals;

/// <summary>One step in a signal's history; written once, never changed, and free of personal data.</summary>
public class SignalEvent : Entity<Guid>
{
    public Guid SignalId { get; private set; }

    public SignalEventType Type { get; private set; }

    /// <summary>The report the step was about, if any.</summary>
    public Guid? ReportId { get; private set; }

    public Guid? ActorId { get; private set; }

    public DateTime OccurredAt { get; private set; }

    protected SignalEvent()
    {
    }

    public SignalEvent(Guid id, Guid signalId, SignalEventType type, Guid? reportId, Guid? actorId, DateTime occurredAt)
        : base(id)
    {
        SignalId = signalId;
        Type = type;
        ReportId = reportId;
        ActorId = actorId;
        OccurredAt = occurredAt;
    }
}
