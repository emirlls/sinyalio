using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Enums;

namespace Sinyalio.Repositories.Platform;

public sealed record DayCount(DateTime Day, int Count);

public sealed record KeyCount(Guid Key, int Count);

public sealed record CityCount(Guid CityId, string CityName, int Count);

public sealed record SignalGrowth(Guid SignalId, string Title, Guid CategoryId, int Gained);

public sealed record ReasonsCount(ScreeningFlag Reasons, int Count);

public sealed record DecisionCounts(int Total, int AutoPublished);

/// <summary>
/// Platform-wide counts for the administrators' dashboard. Every figure is aggregated by the database; only counts
/// and durations come back, never entity rows. Periods are half-open: from inclusive, to exclusive.
/// </summary>
public interface IPlatformStatisticsRepository
{
    Task<List<DayCount>> GetSubmittedReportsPerDayAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<List<DayCount>> GetConfirmationsPerDayAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Published signals still open (emerging, active or stabilizing).</summary>
    Task<int> CountOpenSignalsAsync(CancellationToken cancellationToken = default);

    Task<List<CityCount>> GetOpenSignalsPerCityAsync(CancellationToken cancellationToken = default);

    Task<List<KeyCount>> GetOpenSignalsPerCategoryAsync(CancellationToken cancellationToken = default);

    /// <summary>Published signals by reports joined plus confirmations received since <paramref name="from"/>.</summary>
    Task<List<SignalGrowth>> GetFastestGrowingAsync(DateTime from, int take, CancellationToken cancellationToken = default);

    /// <summary>Open moderation cases by their screening reasons (a combination of flags per row).</summary>
    Task<List<ReasonsCount>> GetOpenCaseReasonsAsync(CancellationToken cancellationToken = default);

    Task<DecisionCounts> CountDecisionsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Minutes from a case opening to a moderator's decision, for cases decided in the period.</summary>
    Task<List<double>> GetManualDecisionMinutesAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    Task<int> CountOpenFlagsAsync(CancellationToken cancellationToken = default);

    Task<int> CountOnProbationAsync(CancellationToken cancellationToken = default);

    /// <summary>Institution actions recorded by any organization in the period.</summary>
    Task<int> CountInstitutionActionsAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);

    /// <summary>Hours from a signal's creation to the first institution action on it, for first actions in the period.</summary>
    Task<List<double>> GetHoursToFirstActionAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
