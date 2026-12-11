using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Sinyalio.Dtos.Platform;
using Sinyalio.Enums;
using Sinyalio.Permissions.Platform;
using Sinyalio.Platform;
using Sinyalio.Repositories.Platform;

namespace Sinyalio.Services.Platform;

[Authorize(PlatformPermissions.Dashboard)]
public class PlatformDashboardAppService : SinyalioAppService, IPlatformDashboardAppService
{
    private const int FastestGrowingCount = 5;
    private static readonly ScreeningFlag[] Reasons = Enum.GetValues<ScreeningFlag>().Where(f => f != ScreeningFlag.None).ToArray();

    private readonly IPlatformStatisticsRepository _statistics;
    private readonly NewUserStatistics _newUsers;
    private readonly PlatformOptions _options;

    public PlatformDashboardAppService(IPlatformStatisticsRepository statistics, NewUserStatistics newUsers,
        IOptions<PlatformOptions> options)
    {
        _newUsers = newUsers;
        _statistics = statistics;
        _options = options.Value;
    }

    public virtual async Task<PlatformDashboardDto> GetAsync(PlatformDashboardInput input, CancellationToken cancellationToken = default)
    {
        var buckets = DashboardBuckets.For(input.Period, Clock.Now);
        var (from, to) = (buckets.From, buckets.To);
        var previousFrom = from - (to - from);

        var reports = await _statistics.GetSubmittedReportsPerDayAsync(previousFrom, to, cancellationToken);
        var users = await _newUsers.GetPerDayAsync(previousFrom, to, cancellationToken);
        var confirmations = await _statistics.GetConfirmationsPerDayAsync(previousFrom, to, cancellationToken);
        var decisions = await _statistics.CountDecisionsAsync(from, to, cancellationToken);
        var categories = await _statistics.GetOpenSignalsPerCategoryAsync(cancellationToken);

        return new PlatformDashboardDto
        {
            Period = input.Period,
            Activity = buckets.Starts.Select(start => new ActivityBucketDto
            {
                Date = start,
                Reports = buckets.Sum(reports, start),
                NewUsers = buckets.Sum(users, start),
                Confirmations = buckets.Sum(confirmations, start)
            }).ToList(),
            Totals = new PlatformTotalsDto
            {
                Reports = Sum(reports, from, to),
                ReportsPrevious = Sum(reports, previousFrom, from),
                NewUsers = Sum(users, from, to),
                NewUsersPrevious = Sum(users, previousFrom, from),
                Confirmations = Sum(confirmations, from, to),
                ConfirmationsPrevious = Sum(confirmations, previousFrom, from),
                OpenSignals = await _statistics.CountOpenSignalsAsync(cancellationToken)
            },
            ByCity = (await _statistics.GetOpenSignalsPerCityAsync(cancellationToken))
                .Select(c => new CitySignalsDto { CityId = c.CityId, CityName = c.CityName, Signals = c.Count }).ToList(),
            ByCategory = categories.Select(c => new CategorySignalsDto { CategoryId = c.Key, Signals = c.Count }).ToList(),
            FastestGrowing = (await _statistics.GetFastestGrowingAsync(from, FastestGrowingCount, cancellationToken))
                .Select(s => new GrowingSignalDto { SignalId = s.SignalId, Title = s.Title, CategoryId = s.CategoryId, Gained = s.Gained })
                .ToList(),
            Moderation = new ModerationStatsDto
            {
                QueueByReason = ByReason(await _statistics.GetOpenCaseReasonsAsync(cancellationToken)),
                Decisions = decisions.Total,
                AutoPublished = decisions.AutoPublished,
                AutoPublishedShare = decisions.Total == 0 ? 0 : (double)decisions.AutoPublished / decisions.Total,
                OpenFlags = await _statistics.CountOpenFlagsAsync(cancellationToken),
                MedianDecisionMinutes = Statistics.Median(await _statistics.GetManualDecisionMinutesAsync(from, to, cancellationToken)),
                OnProbation = await _statistics.CountOnProbationAsync(cancellationToken)
            },
            Organizations = new OrganizationStatsDto
            {
                ActionsRecorded = await _statistics.CountInstitutionActionsAsync(from, to, cancellationToken),
                MedianHoursToFirstAction = Statistics.Median(await _statistics.GetHoursToFirstActionAsync(from, to, cancellationToken))
            },
            System = new SystemStatusDto { LastBackupAt = ReadBackupStamp() }
        };
    }

    private static int Sum(IEnumerable<DayCount> days, DateTime from, DateTime to) =>
        days.Where(d => d.Day >= from && d.Day < to).Sum(d => d.Count);

    /// <summary>A case held for several reasons counts under each of them.</summary>
    private static List<ReasonCountDto> ByReason(IReadOnlyCollection<ReasonsCount> rows) =>
        Reasons
            .Select(reason => new ReasonCountDto { Reason = reason, Count = rows.Where(r => r.Reasons.HasFlag(reason)).Sum(r => r.Count) })
            .Where(r => r.Count > 0)
            .ToList();

    /// <summary>The backup job writes the time (ISO 8601) into the stamp file; failing that, its write time counts.</summary>
    private DateTime? ReadBackupStamp()
    {
        var path = _options.BackupStampPath;
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        return DateTime.TryParse(File.ReadAllText(path).Trim(), null, System.Globalization.DateTimeStyles.AdjustToUniversal | System.Globalization.DateTimeStyles.AssumeUniversal, out var stamped)
            ? stamped
            : File.GetLastWriteTimeUtc(path);
    }
}
