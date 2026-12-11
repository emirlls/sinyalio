using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Events.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Managers.Signals;
using Sinyalio.Managers.Signals.Matching;
using Microsoft.Extensions.Options;
using Sinyalio.Repositories.Signals;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;
using Volo.Abp.EventBus.Local;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// A moderator's decision on a submitted report (spec §5.5): only on a report waiting for one, never on the
/// moderator's own, with a reason the owner sees; every decision closes the case, is written to the report's history and
/// is announced to the owner (<see cref="ReportModeratedEvent"/>).
/// </summary>
public class ModerationManager : DomainService
{
    private readonly IModerationCaseRepository _caseRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IRepository<ReportEvent, Guid> _reportEventRepository;
    private readonly ReportManager _reportManager;
    private readonly SignalLinkManager _signalLinkManager;
    private readonly ISignalRepository _signalRepository;
    private readonly ILocalEventBus _localEventBus;
    private readonly SignalMatcher _signalMatcher;
    private readonly SignalOptions _signalOptions;

    public ModerationManager(
        IModerationCaseRepository caseRepository,
        IReportRepository reportRepository,
        IRepository<ReportEvent, Guid> reportEventRepository,
        ReportManager reportManager,
        SignalLinkManager signalLinkManager,
        ISignalRepository signalRepository,
        ILocalEventBus localEventBus,
        SignalMatcher signalMatcher,
        IOptions<SignalOptions> signalOptions)
    {
        _caseRepository = caseRepository;
        _reportRepository = reportRepository;
        _reportEventRepository = reportEventRepository;
        _reportManager = reportManager;
        _signalLinkManager = signalLinkManager;
        _signalRepository = signalRepository;
        _localEventBus = localEventBus;
        _signalMatcher = signalMatcher;
        _signalOptions = signalOptions.Value;
    }

    /// <summary>
    /// Publishes a report screening found nothing against, with no moderator: it joins the best matching signal when
    /// the match is strong, otherwise it starts a new one. The owner hears the same as after a moderator's approval.
    /// </summary>
    public async Task AutoPublishAsync(Report report, CancellationToken cancellationToken = default)
    {
        var openCase = await _caseRepository.FindOpenByReportAsync(report.Id, cancellationToken)
                       ?? throw new BusinessException(ExceptionCodes.Moderation.NotPending);
        report.Approve();
        await CloseAsync(report, openCase, ModerationDecision.AutoPublished, null, null, null, ReportEventType.Approved, cancellationToken);
        var placedIn = await PlaceAutomaticallyAsync(report, cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportApproved, placedIn);
    }

    /// <param name="categoryId">A corrected category; null keeps the owner's.</param>
    /// <param name="signalId">The signal the report joins; null starts a new one.</param>
    public async Task ApproveAsync(Report report, Guid moderatorId, Guid? categoryId, Guid? subCategoryId, string? note,
        Guid? signalId = null, CancellationToken cancellationToken = default)
    {
        var openCase = await GetOpenCaseAsync(report, moderatorId, cancellationToken);
        if (categoryId is not null && (categoryId != report.CategoryId || subCategoryId != report.SubCategoryId))
        {
            await _reportManager.ReclassifyAsync(report, categoryId.Value, subCategoryId, moderatorId, cancellationToken);
        }

        report.Approve();
        await CloseAsync(report, openCase, ModerationDecision.Approved, null, note, moderatorId, ReportEventType.Approved, cancellationToken);
        var placedIn = await PlaceInSignalAsync(report, moderatorId, signalId, cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportApproved, placedIn);
    }

    /// <summary>Moves a published report to another signal, or to a new one when <paramref name="signalId"/> is null.</summary>
    public async Task MoveAsync(Report report, Guid moderatorId, Guid? signalId, CancellationToken cancellationToken = default)
    {
        EnsurePublished(report);
        var placedIn = await PlaceInSignalAsync(report, moderatorId, signalId, cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportMoved, placedIn);
    }

    /// <summary>Takes a published report off its signal again, with a reason its owner sees.</summary>
    public async Task UnpublishAsync(Report report, Guid moderatorId, ModerationReason reason, string? note,
        CancellationToken cancellationToken = default)
    {
        if (reason == ModerationReason.Other)
        {
            RequireNote(note);
        }

        EnsureNotOwn(report, moderatorId);
        report.Unpublish(reason, note);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
        await _signalLinkManager.UnlinkAsync(report.Id, moderatorId, cancellationToken);
        await _reportEventRepository.InsertAsync(
            new ReportEvent(GuidGenerator.Create(), report.Id, ReportEventType.Unpublished, moderatorId, Clock.Now),
            cancellationToken: cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportUnpublished, null);
    }

    /// <returns>The signal the report is in now.</returns>
    private async Task<Guid> PlaceAutomaticallyAsync(Report report, CancellationToken cancellationToken)
    {
        var best = (await _signalMatcher.FindAsync(
            new MatchQuery(report.CategoryId, report.SubCategoryId, report.Location, report.Title), 1, cancellationToken)).FirstOrDefault();
        if (best is not null && best.Score >= _signalOptions.SuggestedMatchScore)
        {
            await _signalLinkManager.LinkAsync(report, best.Signal, SignalLinkType.Automatic, best.Score, null, cancellationToken);
            return best.Signal.Id;
        }

        return (await _signalLinkManager.CreateForAsync(report, null, SignalLinkType.Automatic, cancellationToken)).Id;
    }

    /// <returns>The signal the report is in now.</returns>
    private async Task<Guid> PlaceInSignalAsync(Report report, Guid moderatorId, Guid? signalId, CancellationToken cancellationToken)
    {
        if (signalId is null)
        {
            return (await _signalLinkManager.CreateForAsync(report, moderatorId, cancellationToken: cancellationToken)).Id;
        }

        var signal = await _signalRepository.GetAsync(signalId.Value, cancellationToken: cancellationToken);
        await _signalLinkManager.LinkAsync(report, signal, SignalLinkType.Manual, null, moderatorId, cancellationToken);
        return signal.Id;
    }

    /// <summary>Handled when the unit of work completes, inside it: the notification is stored with the decision.</summary>
    private Task AnnounceAsync(Report report, NotificationType type, Guid? signalId) =>
        _localEventBus.PublishAsync(new ReportModeratedEvent(report.Id, report.OwnerId, report.Title, type, signalId));

    private static void EnsurePublished(Report report)
    {
        if (report.ModerationStatus != ModerationStatus.Approved || report.Status != ReportStatus.Submitted)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotPublished);
        }
    }

    private static void EnsureNotOwn(Report report, Guid moderatorId)
    {
        if (report.OwnerId == moderatorId)
        {
            throw new BusinessException(ExceptionCodes.Moderation.OwnReport);
        }
    }

    public async Task RejectAsync(Report report, Guid moderatorId, ModerationReason reason, string? note,
        CancellationToken cancellationToken = default)
    {
        if (reason == ModerationReason.Other)
        {
            RequireNote(note);
        }

        var openCase = await GetOpenCaseAsync(report, moderatorId, cancellationToken);
        report.Reject(reason, note);
        await CloseAsync(report, openCase, ModerationDecision.Rejected, reason, note, moderatorId, ReportEventType.Rejected, cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportRejected, null);
    }

    /// <summary>The owner gets the report back as a draft; the note says what to change.</summary>
    public async Task RequestChangesAsync(Report report, Guid moderatorId, ModerationReason reason, string note,
        CancellationToken cancellationToken = default)
    {
        RequireNote(note);
        var openCase = await GetOpenCaseAsync(report, moderatorId, cancellationToken);
        report.RequestChanges(reason, note);
        await CloseAsync(report, openCase, ModerationDecision.ChangesRequested, reason, note, moderatorId,
            ReportEventType.ChangesRequested, cancellationToken);
        await AnnounceAsync(report, NotificationType.ReportChangesRequested, null);
    }

    private async Task<ModerationCase> GetOpenCaseAsync(Report report, Guid moderatorId, CancellationToken cancellationToken)
    {
        EnsureNotOwn(report, moderatorId);
        return await _caseRepository.FindOpenByReportAsync(report.Id, cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Moderation.NotPending);
    }

    private async Task CloseAsync(Report report, ModerationCase openCase, ModerationDecision decision, ModerationReason? reason,
        string? note, Guid? moderatorId, ReportEventType eventType, CancellationToken cancellationToken)
    {
        var now = Clock.Now;
        openCase.Resolve(decision, reason, note, moderatorId, now);
        await _caseRepository.UpdateAsync(openCase, cancellationToken: cancellationToken);
        await _reportRepository.UpdateAsync(report, cancellationToken: cancellationToken);
        await _reportEventRepository.InsertAsync(new ReportEvent(GuidGenerator.Create(), report.Id, eventType, moderatorId, now),
            cancellationToken: cancellationToken);
    }

    private static void RequireNote(string? note)
    {
        if (string.IsNullOrWhiteSpace(note))
        {
            throw new BusinessException(ExceptionCodes.Moderation.NoteRequired);
        }
    }
}
