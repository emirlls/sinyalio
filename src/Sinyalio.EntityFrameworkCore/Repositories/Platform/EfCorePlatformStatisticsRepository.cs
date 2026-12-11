using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Sinyalio.Enums;
using Sinyalio.EntityFrameworkCore;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EntityFrameworkCore;
using Volo.Abp.MultiTenancy;

namespace Sinyalio.Repositories.Platform;

public class EfCorePlatformStatisticsRepository : IPlatformStatisticsRepository, ITransientDependency
{
    private static readonly SignalStatus[] OpenStatuses = [SignalStatus.Emerging, SignalStatus.Active, SignalStatus.Stabilizing];

    private readonly IDbContextProvider<ISinyalioDbContext> _dbContextProvider;
    private readonly IDataFilter _dataFilter;

    public EfCorePlatformStatisticsRepository(IDbContextProvider<ISinyalioDbContext> dbContextProvider, IDataFilter dataFilter)
    {
        _dbContextProvider = dbContextProvider;
        _dataFilter = dataFilter;
    }

    private Task<ISinyalioDbContext> DbAsync() => _dbContextProvider.GetDbContextAsync();

    public async Task<List<DayCount>> GetSubmittedReportsPerDayAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        return await db.Reports
            .Where(r => r.SubmittedAt >= from && r.SubmittedAt < to)
            .GroupBy(r => r.SubmittedAt!.Value.Date)
            .Select(g => new DayCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<DayCount>> GetConfirmationsPerDayAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        return await db.SignalConfirmations
            .Where(c => c.CreationTime >= from && c.CreationTime < to)
            .GroupBy(c => c.CreationTime.Date)
            .Select(g => new DayCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountOpenSignalsAsync(CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        return await db.Signals.CountAsync(s => s.IsPublished && OpenStatuses.Contains(s.Status), cancellationToken);
    }

    public async Task<List<CityCount>> GetOpenSignalsPerCityAsync(CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        var perArea = await db.Signals
            .Where(s => s.IsPublished && OpenStatuses.Contains(s.Status))
            .GroupBy(s => s.AreaId)
            .Select(g => new { AreaId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);

        // A signal lies in a neighbourhood, district or city: walk up (at most two levels) to the city.
        var cityOf = perArea.ToDictionary(a => a.AreaId, a => a.AreaId);
        var names = new Dictionary<Guid, string>();
        var pending = cityOf.Keys.ToHashSet();
        for (var level = 0; level < 3 && pending.Count > 0; level++)
        {
            var ids = pending.ToList();
            var areas = await db.Areas.Where(a => ids.Contains(a.Id))
                .Select(a => new { a.Id, a.ParentId, a.Type, a.Name })
                .ToListAsync(cancellationToken);
            pending.Clear();
            foreach (var area in areas)
            {
                if (area.Type == AreaType.City)
                {
                    names[area.Id] = area.Name;
                }
                else if (area.ParentId is { } parentId)
                {
                    foreach (var key in cityOf.Where(c => c.Value == area.Id).Select(c => c.Key).ToList())
                    {
                        cityOf[key] = parentId;
                    }

                    pending.Add(parentId);
                }
            }
        }

        return perArea
            .Where(a => names.ContainsKey(cityOf[a.AreaId]))
            .GroupBy(a => cityOf[a.AreaId])
            .Select(g => new CityCount(g.Key, names[g.Key], g.Sum(a => a.Count)))
            .OrderByDescending(c => c.Count).ThenBy(c => c.CityName)
            .ToList();
    }

    public async Task<List<KeyCount>> GetOpenSignalsPerCategoryAsync(CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        return await db.Signals
            .Where(s => s.IsPublished && OpenStatuses.Contains(s.Status))
            .GroupBy(s => s.CategoryId)
            .OrderByDescending(g => g.Count())
            .Select(g => new KeyCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<SignalGrowth>> GetFastestGrowingAsync(DateTime from, int take, CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        var joined = await db.SignalReports
            .Where(l => l.IsActive && l.LinkedAt >= from)
            .GroupBy(l => l.SignalId)
            .Select(g => new { SignalId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var confirmed = await db.SignalConfirmations
            .Where(c => c.CreationTime >= from)
            .GroupBy(c => c.SignalId)
            .Select(g => new { SignalId = g.Key, Count = g.Count() })
            .ToListAsync(cancellationToken);
        var gained = joined.Concat(confirmed)
            .GroupBy(x => x.SignalId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Count));
        if (gained.Count == 0)
        {
            return [];
        }

        var ids = gained.Keys.ToList();
        var signals = await db.Signals
            .Where(s => s.IsPublished && ids.Contains(s.Id))
            .Select(s => new { s.Id, s.Title, s.CategoryId })
            .ToListAsync(cancellationToken);
        return signals
            .Select(s => new SignalGrowth(s.Id, s.Title, s.CategoryId, gained[s.Id]))
            .OrderByDescending(s => s.Gained).ThenBy(s => s.Title)
            .Take(take)
            .ToList();
    }

    public async Task<List<ReasonsCount>> GetOpenCaseReasonsAsync(CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        return await db.ModerationCases
            .Where(c => c.Status == ModerationCaseStatus.Open)
            .GroupBy(c => c.Reasons)
            .Select(g => new ReasonsCount(g.Key, g.Count()))
            .ToListAsync(cancellationToken);
    }

    public async Task<DecisionCounts> CountDecisionsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        var decided = db.ModerationCases.Where(c => c.Decision != null && c.ResolvedAt >= from && c.ResolvedAt < to);
        var total = await decided.CountAsync(cancellationToken);
        var automatic = await decided.CountAsync(c => c.Decision == ModerationDecision.AutoPublished, cancellationToken);
        return new DecisionCounts(total, automatic);
    }

    public async Task<List<double>> GetManualDecisionMinutesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        var db = await DbAsync();
        var spans = await db.ModerationCases
            .Where(c => c.Decision != null && c.Decision != ModerationDecision.AutoPublished
                        && c.ResolvedAt >= from && c.ResolvedAt < to)
            .Select(c => new { c.CreationTime, ResolvedAt = c.ResolvedAt!.Value })
            .ToListAsync(cancellationToken);
        return spans.Select(s => Math.Max(0, (s.ResolvedAt - s.CreationTime).TotalMinutes)).ToList();
    }

    public async Task<int> CountOpenFlagsAsync(CancellationToken cancellationToken = default)
    {
        // Flags are deleted when their case is decided, so every flag left belongs to an open case.
        return await (await DbAsync()).ReportFlags.CountAsync(cancellationToken);
    }

    public async Task<int> CountOnProbationAsync(CancellationToken cancellationToken = default)
    {
        return await (await DbAsync()).ModerationStandings.CountAsync(s => s.OnProbation, cancellationToken);
    }

    public async Task<int> CountInstitutionActionsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var db = await DbAsync();
            return await db.InstitutionActions.CountAsync(a => a.CreationTime >= from && a.CreationTime < to, cancellationToken);
        }
    }

    public async Task<List<double>> GetHoursToFirstActionAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default)
    {
        using (_dataFilter.Disable<IMultiTenant>())
        {
            var db = await DbAsync();
            var firsts = db.InstitutionActions
                .GroupBy(a => a.SignalId)
                .Select(g => new { SignalId = g.Key, First = g.Min(a => a.CreationTime) })
                .Where(f => f.First >= from && f.First < to);
            var spans = await firsts
                .Join(db.Signals, f => f.SignalId, s => s.Id, (f, s) => new { f.First, s.CreationTime })
                .ToListAsync(cancellationToken);
            return spans.Select(s => Math.Max(0, (s.First - s.CreationTime).TotalHours)).ToList();
        }
    }
}
