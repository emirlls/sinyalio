using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Constants;
using Sinyalio.Entities.Moderation;
using Sinyalio.Enums;
using Sinyalio.Managers.Signals;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Volo.Abp;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// Citizens flag published reports they think should not be public. Each flag brings the report to a moderator;
/// when <see cref="ModerationOptions.FlagHideThreshold"/> different people flag it, it is taken off its signal until
/// a moderator decides.
/// </summary>
public class ReportFlagManager : DomainService
{
    private readonly IRepository<ReportFlag, Guid> _flagRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IModerationCaseRepository _caseRepository;
    private readonly ISignalRepository _signalRepository;
    private readonly SignalLinkManager _signalLinkManager;
    private readonly ModerationOptions _options;

    public ReportFlagManager(
        IRepository<ReportFlag, Guid> flagRepository,
        IReportRepository reportRepository,
        IModerationCaseRepository caseRepository,
        ISignalRepository signalRepository,
        SignalLinkManager signalLinkManager,
        IOptions<ModerationOptions> options)
    {
        _flagRepository = flagRepository;
        _reportRepository = reportRepository;
        _caseRepository = caseRepository;
        _signalRepository = signalRepository;
        _signalLinkManager = signalLinkManager;
        _options = options.Value;
    }

    public async Task FlagAsync(Guid reportId, Guid userId, FlagReason reason, string? note, CancellationToken cancellationToken = default)
    {
        var report = await _reportRepository.GetAsync(reportId, includeDetails: false, cancellationToken);
        if (report.OwnerId == userId)
        {
            throw new BusinessException(ExceptionCodes.Moderation.OwnReport);
        }

        // Only a report people can read under a signal can be flagged; a hidden one already waits for a moderator.
        if (report.ModerationStatus != ModerationStatus.Approved
            || await _signalRepository.FindActiveLinkAsync(reportId, cancellationToken) is null)
        {
            throw new BusinessException(ExceptionCodes.Moderation.NotPublished);
        }

        if (await _flagRepository.AnyAsync(f => f.ReportId == reportId && f.UserId == userId, cancellationToken))
        {
            throw new BusinessException(ExceptionCodes.Moderation.AlreadyFlagged);
        }

        await _flagRepository.InsertAsync(new ReportFlag(GuidGenerator.Create(), reportId, userId, reason, note, Clock.Now),
            autoSave: true, cancellationToken);

        var openCase = await _caseRepository.FindOpenByReportAsync(reportId, cancellationToken)
                       ?? await _caseRepository.InsertAsync(new ModerationCase(GuidGenerator.Create(), reportId), autoSave: true, cancellationToken);
        var hide = openCase.AddFlag(_options.FlagHideThreshold);
        await _caseRepository.UpdateAsync(openCase, cancellationToken: cancellationToken);
        if (hide)
        {
            await _signalLinkManager.UnlinkAsync(reportId, null, cancellationToken);
        }
    }
}
