using System;
using System.Threading;
using System.Threading.Tasks;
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
/// a time, and a signal's counters are rebuilt after every change. Every step is written to both histories, and the
/// report's owner follows the signal it joins.
/// </summary>
public class SignalLinkManager : DomainService
{
    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<SignalReport, Guid> _linkRepository;
    private readonly IRepository<SignalEvent, Guid> _signalEventRepository;
    private readonly IRepository<ReportEvent, Guid> _reportEventRepository;
    private readonly SignalCalculator _calculator;
    private readonly SignalParticipationManager _participation;

    public SignalLinkManager(
        ISignalRepository signalRepository,
        IRepository<SignalReport, Guid> linkRepository,
        IRepository<SignalEvent, Guid> signalEventRepository,
        IRepository<ReportEvent, Guid> reportEventRepository,
        SignalCalculator calculator,
        SignalParticipationManager participation)
    {
        _signalRepository = signalRepository;
        _linkRepository = linkRepository;
        _signalEventRepository = signalEventRepository;
        _reportEventRepository = reportEventRepository;
        _calculator = calculator;
        _participation = participation;
    }

    /// <summary>Starts a new signal from the report, at its public point.</summary>
    /// <param name="actorId">Who decided; null when screening published the report.</param>
    public async Task<Signal> CreateForAsync(Report report, Guid? actorId, SignalLinkType linkType = SignalLinkType.Manual,
        CancellationToken cancellationToken = default)
    {
        var signal = await _signalRepository.InsertAsync(
            new Signal(GuidGenerator.Create(), report.Title, report.CategoryId, report.PublicLocation, report.AreaId, report.ObservedAt),
            autoSave: true, cancellationToken);
        await RecordAsync(signal.Id, SignalEventType.Created, null, actorId, cancellationToken);
        await LinkAsync(report, signal, linkType, null, actorId, cancellationToken);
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
        await _calculator.RecalculateAsync(signal, cancellationToken);
        // Whoever reported it hears how it goes on; they can stop following.
        await _participation.FollowAsync(signal, report.OwnerId, cancellationToken);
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

    private async Task DeactivateAsync(SignalReport link, Guid? actorId, CancellationToken cancellationToken)
    {
        link.Deactivate(Clock.Now);
        await _linkRepository.UpdateAsync(link, autoSave: true, cancellationToken);
        await RecordAsync(link.SignalId, SignalEventType.ReportUnlinked, link.ReportId, actorId, cancellationToken);
        await _calculator.RecalculateAsync(await _signalRepository.GetAsync(link.SignalId, cancellationToken: cancellationToken), cancellationToken);
    }

    private Task RecordAsync(Guid signalId, SignalEventType type, Guid? reportId, Guid? actorId, CancellationToken cancellationToken) =>
        _signalEventRepository.InsertAsync(new SignalEvent(GuidGenerator.Create(), signalId, type, reportId, actorId, Clock.Now),
            cancellationToken: cancellationToken);
}
