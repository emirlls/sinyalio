using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Signals;

/// <summary>
/// Rebuilds a signal's counters from its rows (active reports and current confirmations), never by adding to them,
/// so handling the same change twice cannot skew them.
/// </summary>
public class SignalCalculator : DomainService
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), AreaConstants.Srid);

    private readonly ISignalRepository _signalRepository;
    private readonly SignalOptions _options;

    public SignalCalculator(ISignalRepository signalRepository, IOptions<SignalOptions> options)
    {
        _signalRepository = signalRepository;
        _options = options.Value;
    }

    public async Task RecalculateAsync(Signal signal, CancellationToken cancellationToken = default)
    {
        var reports = await _signalRepository.GetLinkedReportFactsAsync(signal.Id, cancellationToken);
        var confirmations = await _signalRepository.GetConfirmationFactsAsync(signal.Id, cancellationToken);
        signal.Apply(Statistics(reports, confirmations), _options, Clock.Now);
        await _signalRepository.UpdateAsync(signal, autoSave: true, cancellationToken);
    }

    /// <summary>
    /// People still affected are report owners and supporting confirmers, less anyone who said the problem is gone: a
    /// report owner voting "resolved" stops counting as affected. Supporting observations can move the last-seen time.
    /// </summary>
    public static SignalStatistics Statistics(IReadOnlyCollection<LinkedReportFacts> reports, IReadOnlyCollection<ConfirmationFacts> confirmations)
    {
        if (reports.Count == 0)
        {
            return SignalStatistics.Empty;
        }

        var supporting = confirmations.Where(c => c.Type is ConfirmationType.Experiencing or ConfirmationType.Ongoing).ToList();
        var resolvedBy = confirmations.Where(c => c.Type == ConfirmationType.Resolved).Select(c => c.UserId).ToHashSet();
        var affected = reports.Select(r => r.OwnerId).Concat(supporting.Select(c => c.UserId)).Distinct().Count(id => !resolvedBy.Contains(id));
        var lastSeen = reports.Select(r => r.ObservedAt).Concat(supporting.Select(c => c.ObservedAt)).Max();

        return new SignalStatistics(
            reports.Count,
            affected,
            supporting.Count,
            resolvedBy.Count,
            reports.Min(r => r.ObservedAt),
            lastSeen,
            CentreOf(reports.Select(r => r.PublicLocation)),
            reports.MinBy(r => r.ObservedAt)!.AreaId);
    }

    /// <summary>The centroid of already generalized points, so it reveals no more than they do.</summary>
    private static Point CentreOf(IEnumerable<Point> points)
    {
        var centre = Factory.CreateMultiPoint(points.ToArray()).Centroid;
        centre.SRID = AreaConstants.Srid;
        return centre;
    }
}
