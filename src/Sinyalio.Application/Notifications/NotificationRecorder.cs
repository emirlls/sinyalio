using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Notifications;
using Sinyalio.Enums;
using Sinyalio.LiveUpdates;
using Sinyalio.Repositories.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace Sinyalio.Notifications;

/// <summary>
/// Stores a notification in the unit of work of what it reports, marks its mail as waiting unless the person turned
/// mails off, and tells the person's open connections once that unit of work is committed (so a browser reloading on
/// the event never reads the old state).
/// </summary>
public class NotificationRecorder : ITransientDependency
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IRepository<NotificationPreference, Guid> _preferenceRepository;
    private readonly LiveEventHub _liveEventHub;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;

    public NotificationRecorder(
        INotificationRepository notificationRepository,
        IRepository<NotificationPreference, Guid> preferenceRepository,
        LiveEventHub liveEventHub,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator)
    {
        _notificationRepository = notificationRepository;
        _preferenceRepository = preferenceRepository;
        _liveEventHub = liveEventHub;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
    }

    public async Task RecordAsync(Guid userId, NotificationType type, Guid subjectId, string? subject, Guid? signalId,
        SignalStatus? signalStatus, CancellationToken cancellationToken = default)
    {
        var preference = await _preferenceRepository.FindAsync(userId, cancellationToken: cancellationToken);
        var notification = await _notificationRepository.InsertAsync(
            new Notification(_guidGenerator.Create(), userId, type, subjectId, subject, signalId, signalStatus,
                emailWanted: preference?.EmailEnabled ?? true),
            autoSave: true, cancellationToken);

        var liveEvent = new LiveEventDto(notification.Id, type, subjectId, notification.Subject, signalId, signalStatus);
        var unitOfWork = _unitOfWorkManager.Current;
        if (unitOfWork is null)
        {
            _liveEventHub.Publish(userId, liveEvent);
            return;
        }

        unitOfWork.OnCompleted(() =>
        {
            _liveEventHub.Publish(userId, liveEvent);
            return Task.CompletedTask;
        });
    }
}
