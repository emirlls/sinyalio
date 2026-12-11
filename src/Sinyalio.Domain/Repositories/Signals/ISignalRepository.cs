using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NetTopologySuite.Geometries;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Organizations;
using Volo.Abp.Domain.Repositories;

namespace Sinyalio.Repositories.Signals;

/// <summary>What a signal's counters are rebuilt from: one active report, without its text or exact place.</summary>
/// <summary>One person's current answer about a signal.</summary>
public sealed record ConfirmationFacts(Guid UserId, ConfirmationType Type, DateTime ObservedAt);

public sealed record LinkedReportFacts(Guid OwnerId, DateTime ObservedAt, Point PublicLocation, Guid AreaId);

public sealed record SignalCandidate(Signal Signal, double DistanceMeters);

/// <param name="Bounds">Longitude/latitude box the centre must fall in.</param>
/// <param name="From">Only signals observed on or after this time.</param>
/// <param name="To">Only signals first observed on or before this time.</param>
/// <param name="AreaIds">Only signals in these areas; an empty list matches nothing.</param>
/// <param name="SmallSensitive">Leaves out sensitive signals too few people stand behind.</param>
/// <param name="Ids">Only these signals.</param>
public sealed record SignalQuery(Envelope? Bounds, Guid? CategoryId, IReadOnlyCollection<SignalStatus>? Statuses, DateTime? From, DateTime? To,
    IReadOnlyCollection<Guid>? AreaIds = null, SmallSensitiveFilter? SmallSensitive = null, IReadOnlyCollection<Guid>? Ids = null);

/// <summary>A signal is sensitive when an active report of it is in a sensitive category or subcategory.</summary>
public sealed record SmallSensitiveFilter(IReadOnlyCollection<Guid> SensitiveCategoryIds, int MinContributors);

/// <summary>A public report's text as anyone may read it: no owner, no place, no photos.</summary>
public sealed record PublicSignalReport(Guid ReportId, Guid OwnerId, string Title, string Description, DateTime ObservedAt, Guid AreaId);

public interface ISignalRepository : IRepository<Signal, Guid>
{
    Task<SignalReport?> FindActiveLinkAsync(Guid reportId, CancellationToken cancellationToken = default);

    Task<List<LinkedReportFacts>> GetLinkedReportFactsAsync(Guid signalId, CancellationToken cancellationToken = default);

    Task<List<ConfirmationFacts>> GetConfirmationFactsAsync(Guid signalId, CancellationToken cancellationToken = default);

    /// <summary>The people following the signal.</summary>
    Task<List<Guid>> GetFollowerIdsAsync(Guid signalId, CancellationToken cancellationToken = default);

    /// <summary>Published signals of the category near a point and observed since <paramref name="since"/>, nearest first.</summary>
    Task<List<SignalCandidate>> GetCandidatesAsync(Guid categoryId, Point near, double radiusMeters, DateTime since, int maxCount,
        CancellationToken cancellationToken = default);

    /// <summary>Published signals matching the query, most recently observed first.</summary>
    Task<List<Signal>> GetPublishedListAsync(SignalQuery query, int skipCount, int maxResultCount, CancellationToken cancellationToken = default);

    Task<long> CountPublishedAsync(SignalQuery query, CancellationToken cancellationToken = default);

    /// <summary>Every published signal matching the query, with the people behind it, for aggregate insight.</summary>
    Task<List<InsightSignal>> GetInsightSignalsAsync(SignalQuery query, CancellationToken cancellationToken = default);

    /// <summary>The public reports of a signal, most recently observed first.</summary>
    Task<List<PublicSignalReport>> GetPublicReportsAsync(Guid signalId, int skipCount, int maxResultCount,
        CancellationToken cancellationToken = default);

    Task<long> CountPublicReportsAsync(Guid signalId, CancellationToken cancellationToken = default);
}
