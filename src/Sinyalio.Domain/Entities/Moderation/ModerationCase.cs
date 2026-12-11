using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Moderation;

/// <summary>
/// One submission of a report waiting for, or carrying, a moderator's decision (spec §5.5, §6 ModerationCases).
/// A report sent back for changes and submitted again gets a new case, so the history of decisions is kept.
/// </summary>
public class ModerationCase : CreationAuditedAggregateRoot<Guid>
{
    public Guid ReportId { get; private set; }

    public ModerationCaseStatus Status { get; private set; }

    public ModerationDecision? Decision { get; private set; }

    public ModerationReason? Reason { get; private set; }

    public string? Note { get; private set; }

    public Guid? ResolvedBy { get; private set; }

    /// <summary>When the case was decided or cancelled.</summary>
    public DateTime? ResolvedAt { get; private set; }

    /// <summary>Why screening or citizens brought the report to a moderator; none for a report published at once.</summary>
    public ScreeningFlag Reasons { get; private set; }

    /// <summary>Distinct people who flagged the published report since its last decision.</summary>
    public int FlagCount { get; private set; }

    public ModerationCasePriority Priority { get; private set; }

    protected ModerationCase()
    {
    }

    public ModerationCase(Guid id, Guid reportId, ScreeningFlag reasons = ScreeningFlag.None)
        : base(id)
    {
        ReportId = reportId;
        Status = ModerationCaseStatus.Open;
        Reasons = reasons;
        Priority = ModerationCasePriority.Normal;
    }

    /// <param name="moderatorId">Who decided; null when screening published the report.</param>
    public void Resolve(ModerationDecision decision, ModerationReason? reason, string? note, Guid? moderatorId, DateTime now)
    {
        EnsureOpen();
        Status = ModerationCaseStatus.Resolved;
        Decision = decision;
        Reason = reason;
        Note = ModerationNotes.Normalize(note);
        ResolvedBy = moderatorId;
        ResolvedAt = now;
    }

    /// <summary>
    /// Counts one more person's flag. Below <paramref name="hideThreshold"/> the case waits behind held reports.
    /// </summary>
    /// <returns>True when this flag reaches the threshold, so the report must be hidden.</returns>
    public bool AddFlag(int hideThreshold)
    {
        EnsureOpen();
        Reasons |= ScreeningFlag.Flagged;
        FlagCount++;
        Priority = FlagCount >= hideThreshold || Reasons != ScreeningFlag.Flagged
            ? ModerationCasePriority.Normal
            : ModerationCasePriority.Low;
        return FlagCount == hideThreshold;
    }

    public void Cancel(DateTime now)
    {
        EnsureOpen();
        Status = ModerationCaseStatus.Cancelled;
        ResolvedAt = now;
    }

    private void EnsureOpen()
    {
        if (Status != ModerationCaseStatus.Open)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotPending);
        }
    }
}

/// <summary>A moderator's note: trimmed, empty means none, at most <see cref="ModerationConstants.NoteMaxLength"/>.</summary>
public static class ModerationNotes
{
    public static string? Normalize(string? note)
    {
        var trimmed = note?.Trim();
        return string.IsNullOrEmpty(trimmed)
            ? null
            : Check.Length(trimmed, nameof(note), ModerationConstants.NoteMaxLength);
    }
}
