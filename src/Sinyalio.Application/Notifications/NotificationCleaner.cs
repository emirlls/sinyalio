using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Repositories.Notifications;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Timing;

namespace Sinyalio.Notifications;

/// <summary>Removes notifications past their retention; the report or signal itself keeps the record.</summary>
public class NotificationCleaner : ITransientDependency
{
    private readonly INotificationRepository _notificationRepository;
    private readonly IClock _clock;

    public NotificationCleaner(INotificationRepository notificationRepository, IClock clock)
    {
        _notificationRepository = notificationRepository;
        _clock = clock;
    }

    public Task<int> DeleteExpiredAsync(CancellationToken cancellationToken = default) =>
        _notificationRepository.DeleteOlderThanAsync(_clock.Now.AddDays(-NotificationConstants.RetentionDays), cancellationToken);
}
