using System;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Moderation;

/// <summary>
/// How a person's reports have fared with moderators; its id is the person's user id. After enough removals the
/// person is on probation and every report of theirs waits for a moderator until one lifts it.
/// </summary>
public class ModerationStanding : AggregateRoot<Guid>
{
    /// <summary>Reports removed (rejected or unpublished) for a reason other than being a duplicate.</summary>
    public int RemovalCount { get; private set; }

    public bool OnProbation { get; private set; }

    protected ModerationStanding()
    {
    }

    public ModerationStanding(Guid userId)
        : base(userId)
    {
    }

    public void RecordRemoval(int threshold)
    {
        RemovalCount++;
        if (RemovalCount >= threshold)
        {
            OnProbation = true;
        }
    }

    /// <summary>A moderator gives the person a fresh start.</summary>
    public void LiftProbation()
    {
        OnProbation = false;
        RemovalCount = 0;
    }
}
