using System;
using System.Threading;
using System.Threading.Tasks;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Managers.Reports;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// A moderator's decision on a submitted report (spec §5.5): only on a report waiting for one, never on the
/// moderator's own, with a reason the owner sees; every decision closes the case and is written to the report's history.
/// </summary>
public class ModerationManager : DomainService
{
    private readonly IModerationCaseRepository _caseRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IRepository<ReportEvent, Guid> _reportEventRepository;
    private readonly ReportManager _reportManager;

    public ModerationManager(
        IModerationCaseRepository caseRepository,
        IReportRepository reportRepository,
        IRepository<ReportEvent, Guid> reportEventRepository,
        ReportManager reportManager)
    {
        _caseRepository = caseRepository;
        _reportRepository = reportRepository;
        _reportEventRepository = reportEventRepository;
        _reportManager = reportManager;
    }

    /// <param name="categoryId">A corrected category; null keeps the owner's.</param>
    public async Task ApproveAsync(Report report, Guid moderatorId, Guid? categoryId, Guid? subCategoryId, string? note,
        CancellationToken cancellationToken = default)
    {
        var openCase = await GetOpenCaseAsync(report, moderatorId, cancellationToken);
        if (categoryId is not null && (categoryId != report.CategoryId || subCategoryId != report.SubCategoryId))
        {
            await _reportManager.ReclassifyAsync(report, categoryId.Value, subCategoryId, moderatorId, cancellationToken);
        }

        report.Approve();
        await CloseAsync(report, openCase, ModerationDecision.Approved, null, note, moderatorId, ReportEventType.Approved, cancellationToken);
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
    }

    private async Task<ModerationCase> GetOpenCaseAsync(Report report, Guid moderatorId, CancellationToken cancellationToken)
    {
        if (report.OwnerId == moderatorId)
        {
            throw new BusinessException(ExceptionCodes.Moderation.OwnReport);
        }

        return await _caseRepository.FindOpenByReportAsync(report.Id, cancellationToken)
               ?? throw new BusinessException(ExceptionCodes.Moderation.NotPending);
    }

    private async Task CloseAsync(Report report, ModerationCase openCase, ModerationDecision decision, ModerationReason? reason,
        string? note, Guid moderatorId, ReportEventType eventType, CancellationToken cancellationToken)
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
