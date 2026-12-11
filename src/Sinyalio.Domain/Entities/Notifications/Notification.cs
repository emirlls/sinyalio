using System;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Volo.Abp;
using Volo.Abp.Domain.Entities.Auditing;

namespace Sinyalio.Entities.Notifications;

/// <summary>
/// Tells one person something that concerns them (spec §6.6). Holds no free text: the client and the mail build the
/// message from the type, so it is written in the reader's language and carries no personal data.
/// </summary>
public class Notification : CreationAuditedEntity<Guid>
{
    public Guid UserId { get; private set; }

    public NotificationType Type { get; private set; }

    /// <summary>The report or signal the notification is about.</summary>
    public Guid SubjectId { get; private set; }

    /// <summary>Its title as it was when the notification was made.</summary>
    public string? Subject { get; private set; }

    /// <summary>The signal a report went to, for a report notification.</summary>
    public Guid? SignalId { get; private set; }

    /// <summary>The new status, for a signal status change.</summary>
    public SignalStatus? SignalStatus { get; private set; }

    public DateTime? ReadTime { get; private set; }

    public EmailStatus EmailStatus { get; private set; }

    public int EmailAttempts { get; private set; }

    protected Notification()
    {
    }

    public Notification(Guid id, Guid userId, NotificationType type, Guid subjectId, string? subject, Guid? signalId,
        SignalStatus? signalStatus, bool emailWanted) : base(id)
    {
        UserId = Check.NotDefaultOrNull<Guid>(userId, nameof(userId));
        Type = Enum.IsDefined(type) ? type : throw new ArgumentOutOfRangeException(nameof(type));
        SubjectId = Check.NotDefaultOrNull<Guid>(subjectId, nameof(subjectId));
        Subject = Shorten(subject);
        SignalId = signalId;
        SignalStatus = signalStatus;
        EmailStatus = emailWanted ? EmailStatus.Pending : EmailStatus.None;
    }

    public bool IsRead => ReadTime.HasValue;

    /// <summary>Keeps the first read time.</summary>
    public void MarkRead(DateTime now)
    {
        ReadTime ??= now;
    }

    public void EmailSent()
    {
        EmailStatus = EmailStatus.Sent;
    }

    /// <summary>Counts a failed attempt; after the last one the mail is given up.</summary>
    public void EmailFailed()
    {
        EmailAttempts++;
        if (EmailAttempts >= NotificationConstants.MaxEmailAttempts)
        {
            EmailStatus = EmailStatus.Failed;
        }
    }

    /// <summary>A notification must never fail the decision it reports: an overlong title is cut, not rejected.</summary>
    private static string? Shorten(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return null;
        }

        return trimmed.Length <= NotificationConstants.SubjectMaxLength
            ? trimmed
            : trimmed[..NotificationConstants.SubjectMaxLength].TrimEnd();
    }
}
