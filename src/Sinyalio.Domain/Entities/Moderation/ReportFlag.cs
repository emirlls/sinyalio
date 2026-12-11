using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Entities.Moderation;

/// <summary>One person's flag on a published report; a person flags a report once until a moderator decides on it.</summary>
public class ReportFlag : Entity<Guid>
{
    public Guid ReportId { get; private set; }

    public Guid UserId { get; private set; }

    public FlagReason Reason { get; private set; }

    public string? Note { get; private set; }

    public DateTime FlaggedAt { get; private set; }

    protected ReportFlag()
    {
    }

    public ReportFlag(Guid id, Guid reportId, Guid userId, FlagReason reason, string? note, DateTime flaggedAt)
        : base(id)
    {
        ReportId = reportId;
        UserId = userId;
        Reason = reason;
        Note = ModerationNotes.Normalize(note) is { } trimmed ? Volo.Abp.Check.Length(trimmed, nameof(note), ModerationConstants.FlagNoteMaxLength) : null;
        FlaggedAt = flaggedAt;
    }
}
