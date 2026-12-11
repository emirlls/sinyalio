using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Sinyalio.Constants;
using Sinyalio.Enums;
using Sinyalio.Repositories.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Uow;

namespace Sinyalio.Notifications;

/// <summary>
/// One pass over the waiting notification mails. Each mail is sent and marked in its own unit of work, so one failure
/// spoils nothing else; a failed mail waits for the next pass, up to the last attempt. A mail can go out twice only if
/// the process stops between sending it and saving that it was sent.
/// </summary>
public class NotificationEmailSender : ITransientDependency
{
    /// <summary>A pass stops here even if mails keep arriving; the next pass goes on.</summary>
    private const int MaxPerPass = 10 * NotificationConstants.EmailBatchSize;

    private readonly INotificationRepository _notificationRepository;
    private readonly INotificationMailer _mailer;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public NotificationEmailSender(INotificationRepository notificationRepository, INotificationMailer mailer,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _notificationRepository = notificationRepository;
        _mailer = mailer;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public ILogger<NotificationEmailSender> Logger { get; set; } = NullLogger<NotificationEmailSender>.Instance;

    public async Task SendPendingAsync(CancellationToken cancellationToken = default)
    {
        var tried = new HashSet<Guid>();
        while (tried.Count < MaxPerPass)
        {
            var batch = await NextBatchAsync(tried, cancellationToken);
            if (batch.Count == 0)
            {
                return;
            }

            foreach (var id in batch)
            {
                tried.Add(id);
                await SendAsync(id, cancellationToken);
            }
        }
    }

    private async Task<List<Guid>> NextBatchAsync(IReadOnlyCollection<Guid> tried, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        var ids = await _notificationRepository.GetPendingEmailIdsAsync(NotificationConstants.EmailBatchSize, tried, cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
        return ids;
    }

    private async Task SendAsync(Guid id, CancellationToken cancellationToken)
    {
        using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true);
        // Retention may have deleted it since the batch was listed; the rest of the pass goes on.
        var notification = await _notificationRepository.FindAsync(id, cancellationToken: cancellationToken);
        if (notification is null || notification.EmailStatus != EmailStatus.Pending)
        {
            return;
        }

        try
        {
            await _mailer.SendAsync(new NotificationMail(notification.Id, notification.UserId, notification.Type, notification.SubjectId,
                notification.Subject, notification.SignalId, notification.SignalStatus), cancellationToken);
            notification.EmailSent();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Logger.LogWarning(exception, "The mail of notification {NotificationId} could not be sent.", id);
            notification.EmailFailed();
        }

        await _notificationRepository.UpdateAsync(notification, cancellationToken: cancellationToken);
        await unitOfWork.CompleteAsync(cancellationToken);
    }
}
