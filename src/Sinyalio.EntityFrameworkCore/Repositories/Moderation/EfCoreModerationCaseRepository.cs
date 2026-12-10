using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Extensions;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Moderation;

public class EfCoreModerationCaseRepository
    : EfCoreRepository<ISinyalioDbContext, ModerationCase, Guid>, IModerationCaseRepository
{
    public EfCoreModerationCaseRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<ModerationCase?> FindOpenByReportAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .FirstOrDefaultAsync(c => c.ReportId == reportId && c.Status == ModerationCaseStatus.Open, GetCancellationToken(cancellationToken));
    }

    public async Task<List<ModerationCase>> GetByReportAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        return await (await GetQueryableAsync())
            .Where(c => c.ReportId == reportId)
            .OrderByDescending(c => c.CreationTime)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Report>> GetQueueAsync(
        Guid? cityId,
        Guid? categoryId,
        int skipCount,
        int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await Queue(dbContext, dbContext.Reports.IncludeDetails(), cityId, categoryId)
            .OrderBy(r => r.SubmittedAt)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> CountQueueAsync(Guid? cityId, Guid? categoryId, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await Queue(dbContext, dbContext.Reports, cityId, categoryId).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private static IQueryable<Report> Queue(ISinyalioDbContext dbContext, IQueryable<Report> reports, Guid? cityId, Guid? categoryId)
    {
        var openCases = dbContext.ModerationCases.Where(c => c.Status == ModerationCaseStatus.Open);
        var query = reports.Where(r => openCases.Any(c => c.ReportId == r.Id));
        if (categoryId is not null)
        {
            query = query.Where(r => r.CategoryId == categoryId);
        }

        if (cityId is not null)
        {
            // Areas are three levels deep: city → district → neighbourhood.
            var areas = dbContext.Areas;
            query = query.Where(r => areas.Any(a => a.Id == r.AreaId &&
                (a.Id == cityId || a.ParentId == cityId || areas.Any(p => p.Id == a.ParentId && p.ParentId == cityId))));
        }

        return query;
    }
}
