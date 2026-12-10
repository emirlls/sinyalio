using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Sinyalio.Constants;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Repositories.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Signals;

/// <summary>
/// Keeps reports and signals linked (REFERENCE_MAPPING §3): a report counts towards one signal of its own category at
/// a time, and a signal's counters are rebuilt from its active reports after every change. Every step is written to
/// both histories.
/// </summary>
public class SignalLinkManager : DomainService
{
    private static readonly GeometryFactory Factory = new(new PrecisionModel(), AreaConstants.Srid);

    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<SignalReport, Guid> _linkRepository;
    private readonly IRepository<SignalEvent, Guid> _signalEventRepository;
    private readonly IRepository<ReportEvent, Guid> _reportEventRepository;
    private readonly SignalOptions _options;

    public SignalLinkManager(
        ISignalRepository signalRepository,
        IRepository<SignalReport, Guid> linkRepository,
        IRepository<SignalEvent, Guid> signalEventRepository,
        IRepository<ReportEvent, Guid> reportEventRepository,
        IOptions<SignalOptions> options)
    {
        _signalRepository = signalRepository;
        _linkRepository = linkRepository;
        _signalEventRepository = signalEventRepository;
        _reportEventRepository = reportEventRepository;
        _options = options.Value;
    }

    /// <summary>Starts a new signal from the report, at its public point.</summary>
    public async Task<Signal> CreateForAsync(Report report, Guid actorId, CancellationToken cancellationToken = default)
    {
        var signal = await _signalRepository.InsertAsync(
            new Signal(GuidGenerator.Create(), report.Title, report.CategoryId, report.PublicLocation, report.AreaId, report.ObservedAt),
            autoSave: true, cancellationToken);
        await RecordAsync(signal.Id, SignalEventType.Created, null, actorId, cancellationToken);
        await LinkAsync(report, signal, SignalLinkType.Manual, null, actorId, cancellationToken);
        return signal;
    }

    /// <summary>Links the report to the signal, moving it out of the signal it was in.</summary>
    public async Task LinkAsync(Report report, Signal signal, SignalLinkType linkType, double? matchScore, Guid? actorId,
        CancellationToken cancellationToken = default)
    {
        if (signal.CategoryId != report.CategoryId)
        {
            throw new BusinessException(ExceptionCodes.Signal.CategoryMismatch);
        }

        var current = await _signalRepository.FindActiveLinkAsync(report.Id, cancellationToken);
        if (current?.SignalId == signal.Id)
        {
            return;
        }

        if (current is not null)
        {
            await DeactivateAsync(current, actorId, cancellationToken);
        }

        await _linkRepository.InsertAsync(
            new SignalReport(GuidGenerator.Create(), signal.Id, report.Id, linkType, matchScore, actorId, Clock.Now),
            autoSave: true, cancellationToken);
        await RecordAsync(signal.Id, SignalEventType.ReportLinked, report.Id, actorId, cancellationToken);
        await _reportEventRepository.InsertAsync(
            new ReportEvent(GuidGenerator.Create(), report.Id, ReportEventType.LinkedToSignal, actorId, Clock.Now),
            cancellationToken: cancellationToken);
        await RecalculateAsync(signal, cancellationToken);
    }

    /// <summary>Takes the report out of its signal, if it is in one.</summary>
    public async Task UnlinkAsync(Guid reportId, Guid? actorId, CancellationToken cancellationToken = default)
    {
        var current = await _signalRepository.FindActiveLinkAsync(reportId, cancellationToken);
        if (current is not null)
        {
            await DeactivateAsync(current, actorId, cancellationToken);
        }
    }

    /// <summary>Rebuilds the signal's counters and centre from its active reports.</summary>
    public async Task RecalculateAsync(Signal signal, CancellationToken cancellationToken = default)
    {
        var reports = await _signalRepository.GetLinkedReportFactsAsync(signal.Id, cancellationToken);
        var stats = reports.Count == 0
            ? SignalStatistics.Empty
            : new SignalStatistics(
                reports.Count,
                reports.Select(r => r.OwnerId).Distinct().Count(),
                0,
                0,
                reports.Min(r => r.ObservedAt),
                reports.Max(r => r.ObservedAt),
                CentreOf(reports.Select(r => r.PublicLocation)),
                reports.MinBy(r => r.ObservedAt)!.AreaId);
        signal.Apply(stats, _options, Clock.Now);
        await _signalRepository.UpdateAsync(signal, autoSave: true, cancellationToken);
    }

    private async Task DeactivateAsync(SignalReport link, Guid? actorId, CancellationToken cancellationToken)
    {
        link.Deactivate(Clock.Now);
        await _linkRepository.UpdateAsync(link, autoSave: true, cancellationToken);
        await RecordAsync(link.SignalId, SignalEventType.ReportUnlinked, link.ReportId, actorId, cancellationToken);
        await RecalculateAsync(await _signalRepository.GetAsync(link.SignalId, cancellationToken: cancellationToken), cancellationToken);
    }

    private Task RecordAsync(Guid signalId, SignalEventType type, Guid? reportId, Guid? actorId, CancellationToken cancellationToken) =>
        _signalEventRepository.InsertAsync(new SignalEvent(GuidGenerator.Create(), signalId, type, reportId, actorId, Clock.Now),
            cancellationToken: cancellationToken);

    /// <summary>The centroid of already generalized points, so it reveals no more than they do.</summary>
    private static Point CentreOf(System.Collections.Generic.IEnumerable<Point> points)
    {
        var centre = Factory.CreateMultiPoint(points.ToArray()).Centroid;
        centre.SRID = AreaConstants.Srid;
        return centre;
    }
}
