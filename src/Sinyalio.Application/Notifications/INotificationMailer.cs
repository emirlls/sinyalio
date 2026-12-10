using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Enums;

namespace Sinyalio.Notifications;

/// <summary>What a notification mail is about; the mailer finds the address and writes the text.</summary>
public sealed record NotificationMail(
    Guid NotificationId,
    Guid UserId,
    NotificationType Type,
    Guid SubjectId,
    string? Subject,
    Guid? SignalId,
    SignalStatus? SignalStatus);

/// <summary>
/// Sends a notification by mail. Throws when the mail could not be sent, so it is tried again; a person with no
/// confirmed address is nothing to send and returns quietly.
/// </summary>
public interface INotificationMailer
{
    Task SendAsync(NotificationMail mail, CancellationToken cancellationToken = default);
}
