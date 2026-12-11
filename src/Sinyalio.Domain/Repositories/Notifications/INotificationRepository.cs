using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Entities.Notifications;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Notifications;

public interface INotificationRepository : IRepository<Notification, Guid>
{
    /// <summary>Newest first.</summary>
    Task<List<Notification>> GetOwnedListAsync(Guid userId, int maxCount, CancellationToken cancellationToken = default);

    Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Notification?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default);

    Task<List<Notification>> GetUnreadOwnedListAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Notifications whose mail waits, oldest first, leaving out those already tried in this pass.</summary>
    Task<List<Guid>> GetPendingEmailIdsAsync(int maxCount, IReadOnlyCollection<Guid> exclude, CancellationToken cancellationToken = default);

    Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default);
}
