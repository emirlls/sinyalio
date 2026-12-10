using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Reports;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Extensions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Reports;

public class EfCoreReportRepository : EfCoreRepository<ISinyalioDbContext, Report, Guid>, IReportRepository
{
    public EfCoreReportRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public override async Task<IQueryable<Report>> WithDetailsAsync()
    {
        return (await GetQueryableAsync()).IncludeDetails();
    }

    public async Task<Report?> FindOwnedAsync(Guid id, Guid ownerId, CancellationToken cancellationToken = default)
    {
        return await (await WithDetailsAsync())
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerId == ownerId, GetCancellationToken(cancellationToken));
    }

    public async Task<List<Report>> GetOwnedListAsync(
        Guid ownerId,
        ReportStatus? status,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await Owned(await WithDetailsAsync(), ownerId, status)
            .OrderByDescending(r => r.CreationTime)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> CountOwnedAsync(Guid ownerId, ReportStatus? status, CancellationToken cancellationToken = default)
    {
        return await Owned(await GetQueryableAsync(), ownerId, status).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<int> CountSubmittedSinceAsync(Guid ownerId, DateTime since, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .CountAsync(r => r.OwnerId == ownerId && r.SubmittedAt >= since, GetCancellationToken(cancellationToken));
    }

    private static IQueryable<Report> Owned(IQueryable<Report> query, Guid ownerId, ReportStatus? status) =>
        query.Where(r => r.OwnerId == ownerId).Where(r => status == null || r.Status == status);
}
