using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Moderation.Screening;
using Sinyalio.Repositories.Reports;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Domain.Services;

namespace Sinyalio.Managers.Moderation;

/// <summary>
/// Decides whether a submitted report can be published at once: it is held for a moderator when its text carries
/// personal data or abusive words, when its owner submits too many reports in a short time, or is on probation.
/// </summary>
public class ReportScreening : DomainService
{
    private readonly IReportRepository _reportRepository;
    private readonly IRepository<ModerationStanding, Guid> _standingRepository;
    private readonly ModerationOptions _options;

    public ReportScreening(IReportRepository reportRepository, IRepository<ModerationStanding, Guid> standingRepository,
        IOptions<ModerationOptions> options)
    {
        _reportRepository = reportRepository;
        _standingRepository = standingRepository;
        _options = options.Value;
    }

    /// <returns>Why the report must wait; <see cref="ScreeningFlag.None"/> when it can be published.</returns>
    public async Task<ScreeningFlag> ScreenAsync(Report report, CancellationToken cancellationToken = default)
    {
        var flags = ScreeningFlag.None;
        var text = report.Title + "\n" + report.Description;
        if (PersonalDataDetector.Contains(text))
        {
            flags |= ScreeningFlag.PersonalData;
        }

        if (AbusiveLanguageDetector.FromEmbeddedList().Contains(text))
        {
            flags |= ScreeningFlag.AbusiveLanguage;
        }

        // The count includes this report, which is already submitted.
        var recent = await _reportRepository.CountSubmittedSinceAsync(report.OwnerId, Clock.Now - _options.BurstWindow, cancellationToken);
        if (recent > _options.BurstLimit)
        {
            flags |= ScreeningFlag.Burst;
        }

        var standing = await _standingRepository.FindAsync(report.OwnerId, cancellationToken: cancellationToken);
        if (standing?.OnProbation == true)
        {
            flags |= ScreeningFlag.Probation;
        }

        return flags;
    }
}
