using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.Organizations;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace Sinyalio.Repositories.Signals;

public class EfCoreSignalRepository : EfCoreRepository<ISinyalioDbContext, Signal, Guid>, ISignalRepository
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), AreaConstants.Srid);

    public EfCoreSignalRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider)
        : base(dbContextProvider)
    {
    }

    public async Task<SignalReport?> FindActiveLinkAsync(Guid reportId, CancellationToken cancellationToken = default)
    {
        return await (await GetDbContextAsync()).SignalReports
            .FirstOrDefaultAsync(l => l.ReportId == reportId && l.IsActive, GetCancellationToken(cancellationToken));
    }

    public async Task<List<LinkedReportFacts>> GetLinkedReportFactsAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await ActiveReports(dbContext, signalId)
            .Select(r => new LinkedReportFacts(r.OwnerId, r.ObservedAt, r.PublicLocation, r.AreaId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<ConfirmationFacts>> GetConfirmationFactsAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await dbContext.SignalConfirmations
            .Where(c => c.SignalId == signalId)
            .Select(c => new ConfirmationFacts(c.UserId, c.Type, c.ObservedAt))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<Guid>> GetFollowerIdsAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await dbContext.SignalFollows
            .Where(f => f.SignalId == signalId)
            .Select(f => f.UserId)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<SignalCandidate>> GetCandidatesAsync(Guid categoryId, Point near, double radiusMeters, DateTime since,
        int maxCount, CancellationToken cancellationToken = default)
    {
        var rows = await (await GetQueryableAsync())
            .Where(s => s.IsPublished && s.CategoryId == categoryId && s.LastObservedAt >= since)
            .Where(s => EF.Functions.IsWithinDistance(s.Center, near, radiusMeters, true))
            .Select(s => new { Signal = s, Distance = EF.Functions.Distance(s.Center, near, true) })
            .OrderBy(x => x.Distance)
            .Take(maxCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
        return rows.Select(x => new SignalCandidate(x.Signal, x.Distance)).ToList();
    }

    public async Task<List<Signal>> GetPublishedListAsync(SignalQuery query, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        return await Published(await GetDbContextAsync(), query)
            .OrderByDescending(s => s.LastObservedAt)
            .ThenBy(s => s.Id)
            .Skip(skipCount)
            .Take(maxResultCount)
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> CountPublishedAsync(SignalQuery query, CancellationToken cancellationToken = default)
    {
        return await Published(await GetDbContextAsync(), query).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<List<InsightSignal>> GetInsightSignalsAsync(SignalQuery query, CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        var token = GetCancellationToken(cancellationToken);
        var signals = Published(dbContext, query);
        var ids = signals.Select(s => s.Id);
        var rows = await signals
            .Select(s => new { s.Id, s.CategoryId, s.Status, s.FirstObservedAt })
            .ToListAsync(token);
        var owners = await dbContext.SignalReports
            .Where(l => l.IsActive && ids.Contains(l.SignalId))
            .Join(dbContext.Reports, l => l.ReportId, r => r.Id, (l, r) => new { l.SignalId, UserId = r.OwnerId })
            .ToListAsync(token);
        var confirmers = await dbContext.SignalConfirmations
            .Where(c => ids.Contains(c.SignalId))
            .Select(c => new { c.SignalId, c.UserId })
            .ToListAsync(token);
        var people = owners.Concat(confirmers).ToLookup(p => p.SignalId, p => p.UserId);
        return rows
            .Select(s => new InsightSignal(s.Id, s.CategoryId, s.Status, s.FirstObservedAt, people[s.Id].Distinct().ToList()))
            .ToList();
    }

    public async Task<List<PublicSignalReport>> GetPublicReportsAsync(Guid signalId, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default)
    {
        var dbContext = await GetDbContextAsync();
        return await PublicReports(dbContext, signalId)
            .OrderByDescending(r => r.ObservedAt)
            .Skip(skipCount)
            .Take(maxResultCount)
            .Select(r => new PublicSignalReport(r.Id, r.OwnerId, r.Title, r.Description, r.ObservedAt, r.AreaId))
            .ToListAsync(GetCancellationToken(cancellationToken));
    }

    public async Task<long> CountPublicReportsAsync(Guid signalId, CancellationToken cancellationToken = default)
    {
        return await PublicReports(await GetDbContextAsync(), signalId).LongCountAsync(GetCancellationToken(cancellationToken));
    }

    private static IQueryable<Report> ActiveReports(ISinyalioDbContext dbContext, Guid signalId) =>
        dbContext.Reports.Where(r => dbContext.SignalReports.Any(l => l.SignalId == signalId && l.ReportId == r.Id && l.IsActive));

    private static IQueryable<Report> PublicReports(ISinyalioDbContext dbContext, Guid signalId) =>
        ActiveReports(dbContext, signalId).Where(r => r.Visibility == ReportVisibility.Public);

    private static IQueryable<Signal> Published(ISinyalioDbContext dbContext, SignalQuery query)
    {
        var result = dbContext.Signals.Where(s => s.IsPublished);
        if (query.Ids is not null)
        {
            var ids = query.Ids.ToList();
            result = result.Where(s => ids.Contains(s.Id));
        }

        if (query.AreaIds is not null)
        {
            var areaIds = query.AreaIds.ToList();
            result = result.Where(s => areaIds.Contains(s.AreaId));
        }

        if (query.Bounds is not null)
        {
            var box = Factory.ToGeometry(query.Bounds);
            result = result.Where(s => box.Intersects(s.Center));
        }

        if (query.CategoryId is not null)
        {
            result = result.Where(s => s.CategoryId == query.CategoryId);
        }

        if (query.Statuses is { Count: > 0 })
        {
            var statuses = query.Statuses.ToList();
            result = result.Where(s => statuses.Contains(s.Status));
        }

        if (query.From is not null)
        {
            result = result.Where(s => s.LastObservedAt >= query.From);
        }

        if (query.To is not null)
        {
            result = result.Where(s => s.FirstObservedAt <= query.To);
        }

        if (query.SmallSensitive is { } small)
        {
            var sensitive = small.SensitiveCategoryIds.ToList();
            result = result.Where(s => s.ContributorCount >= small.MinContributors || !dbContext.SignalReports.Any(l =>
                l.SignalId == s.Id && l.IsActive && dbContext.Reports.Any(r => r.Id == l.ReportId &&
                    (sensitive.Contains(r.CategoryId) || (r.SubCategoryId != null && sensitive.Contains(r.SubCategoryId.Value))))));
        }

        return result;
    }
}
