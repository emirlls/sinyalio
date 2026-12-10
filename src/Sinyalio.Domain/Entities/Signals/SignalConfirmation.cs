using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Signals;

/// <summary>
/// One person's answer about a signal (spec §3.3); a later answer replaces it, the change history lives in
/// <see cref="SignalEvent"/>. Never shown with the person: public views only count answers.
/// </summary>
public class SignalConfirmation : CreationAuditedEntity<Guid>
{
    public Guid SignalId { get; private set; }

    public Guid UserId { get; private set; }

    public ConfirmationType Type { get; private set; }

    /// <summary>Unmoderated, so never public.</summary>
    public string? Comment { get; private set; }

    public DateTime ObservedAt { get; private set; }

    public DateTime? LastModificationTime { get; private set; }

    protected SignalConfirmation()
    {
    }

    public SignalConfirmation(Guid id, Guid signalId, Guid userId, ConfirmationType type, string? comment, DateTime observedAt)
        : base(id)
    {
        SignalId = signalId;
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Set(type, comment, observedAt);
    }

    /// <summary>Supports the signal: the person still has the problem.</summary>
    public bool Supports => Type is ConfirmationType.Experiencing or ConfirmationType.Ongoing;

    public void Change(ConfirmationType type, string? comment, DateTime observedAt, DateTime now)
    {
        Set(type, comment, observedAt);
        LastModificationTime = now;
    }

    private void Set(ConfirmationType type, string? comment, DateTime observedAt)
    {
        Type = Enum.IsDefined(type) ? type : throw new ArgumentOutOfRangeException(nameof(type));
        var trimmed = comment?.Trim();
        Comment = string.IsNullOrEmpty(trimmed)
            ? null
            : Check.Length(trimmed, nameof(comment), SignalConstants.ConfirmationCommentMaxLength);
        ObservedAt = observedAt;
    }
}
