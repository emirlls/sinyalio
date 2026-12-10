using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Notifications;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Notifications;

public class EfCoreNotificationRepository : EfCoreRepository<ISinyalioDbContext, Notification, Guid>, INotificationRepository
{
    public EfCoreNotificationRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider) : base(dbContextProvider)
    {
    }

    public async Task<List<Notification>> GetOwnedListAsync(Guid userId, int maxCount, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreationTime)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> GetUnreadCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .CountAsync(n => n.UserId == userId && n.ReadTime == null, GetCancellationToken(cancellationToken));
    }

    public async Task<Notification?> FindOwnedAsync(Guid id, Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Notification>> GetUnreadOwnedListAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(n => n.UserId == userId && n.ReadTime == null)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetPendingEmailIdsAsync(int maxCount, IReadOnlyCollection<Guid> exclude,
        CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(n => n.EmailStatus == EmailStatus.Pending && !exclude.Contains(n.Id))
            .OrderBy(n => n.CreationTime)
            .Select(n => n.Id)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> DeleteOlderThanAsync(DateTime before, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(n => n.CreationTime < before)
            .ExecuteDeleteAsync(GetCancellationToken(cancellationToken));
    }
}
