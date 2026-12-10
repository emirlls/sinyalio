using System;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Signals;

/// <summary>A person wants to hear about a signal's important changes; private to them.</summary>
public class SignalFollow : CreationAuditedEntity<Guid>
{
    public Guid SignalId { get; private set; }

    public Guid UserId { get; private set; }

    protected SignalFollow()
    {
    }

    public SignalFollow(Guid id, Guid signalId, Guid userId) : base(id)
    {
        SignalId = signalId;
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
    }
}
