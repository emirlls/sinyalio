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

    public async Task<List<ModerationQueueEntry>> GetQueueAsync(ModerationQueueQuery query, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var cases = Queue(dbContext, query);
        var ordered = query.View == ModerationQueueView.NeedsReview
            ? cases.OrderBy(c => c.Priority == ModerationCasePriority.Normal ? 0 : 1).ThenBy(c => c.CreationTime)
            : cases.OrderByDescending(c => c.ResolvedAt);
        var page = await ordered.ThenBy(c => c.Id).Skip(skipCount).Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));

        var reportIds = page.Select(c => c.ReportId).ToList();
        var reports = await dbContext.Reports.IncludeDetails().Where(r => reportIds.Contains(r.Id))
            .ToDictionaryAsync(r => r.Id, GetCancellationToken(cancellationToken));
        return page.Select(c => new ModerationQueueEntry(reports[c.ReportId], c)).ToList();
    }

    public async Task<long> CountQueueAsync(ModerationQueueQuery query, CancellationToken cancellationToken = default)
    {
        return await Queue(await GetDbContextAsync(), query).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private static IQueryable<ModerationCase> Queue(ISinyalioDbContext dbContext, ModerationQueueQuery query)
    {
        var cases = query.View switch
        {
            ModerationQueueView.NeedsReview => dbContext.ModerationCases.Where(c => c.Status == ModerationCaseStatus.Open),
            ModerationQueueView.RecentlyPublished => dbContext.ModerationCases.Where(c => c.Status == ModerationCaseStatus.Resolved
                && c.Decision == ModerationDecision.AutoPublished && c.ResolvedAt >= query.PublishedSince),
            _ => dbContext.ModerationCases.Where(c => c.Status == ModerationCaseStatus.Resolved
                && c.Decision != ModerationDecision.AutoPublished)
        };

        var reports = dbContext.Reports.AsQueryable();
        if (query.CategoryId is not null)
        {
            reports = reports.Where(r => r.CategoryId == query.CategoryId);
        }

        if (query.CityId is not null)
        {
            // Areas are three levels deep: city → district → neighbourhood.
            var areas = dbContext.Areas;
            var cityId = query.CityId;
            reports = reports.Where(r => areas.Any(a => a.Id == r.AreaId &&
                (a.Id == cityId || a.ParentId == cityId || areas.Any(p => p.Id == a.ParentId && p.ParentId == cityId))));
        }

        return cases.Where(c => reports.Any(r => r.Id == c.ReportId));
    }
}
