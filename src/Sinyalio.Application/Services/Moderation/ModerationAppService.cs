using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Moderation;
using Sinyalio.Entities.Moderation;
using Sinyalio.Entities.Reports;
using Sinyalio.Enums;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Reports;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Moderation;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Sinyalio.Managers.Signals;
using Sinyalio.Managers.Signals.Matching;
using Sinyalio.Services.Signals;
using Microsoft.Extensions.Options;
using Sinyalio.Services.Reports;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Content;
using Volo.Abp.Domain.Entities;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Volo.Abp.Users;

namespace Sinyalio.Services.Moderation;

[Authorize(ModerationPermissions.Default)]
public class ModerationAppService : SinyalioAppService, IModerationAppService
{
    private const int MaxCandidates = 10;

    private readonly IModerationCaseRepository _caseRepository;
    private readonly IReportRepository _reportRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly IIdentityUserRepository _userRepository;
    private readonly ModerationManager _moderationManager;
    private readonly ReportAttachmentManager _attachmentManager;
    private readonly ISignalRepository _signalRepository;
    private readonly SignalMatcher _signalMatcher;
    private readonly SignalOptions _signalOptions;
    private readonly IRepository<ModerationStanding, Guid> _standingRepository;
    private readonly ModerationOptions _moderationOptions;

    public ModerationAppService(
        IModerationCaseRepository caseRepository,
        IReportRepository reportRepository,
        IAreaRepository areaRepository,
        IIdentityUserRepository userRepository,
        ModerationManager moderationManager,
        ReportAttachmentManager attachmentManager,
        ISignalRepository signalRepository,
        SignalMatcher signalMatcher,
        IOptions<SignalOptions> signalOptions,
        IRepository<ModerationStanding, Guid> standingRepository,
        IOptions<ModerationOptions> moderationOptions)
    {
        _caseRepository = caseRepository;
        _reportRepository = reportRepository;
        _areaRepository = areaRepository;
        _userRepository = userRepository;
        _moderationManager = moderationManager;
        _attachmentManager = attachmentManager;
        _signalRepository = signalRepository;
        _signalMatcher = signalMatcher;
        _signalOptions = signalOptions.Value;
        _standingRepository = standingRepository;
        _moderationOptions = moderationOptions.Value;
    }

    public virtual async Task<PagedResultDto<ModerationQueueItemDto>> GetQueueAsync(ModerationQueueInput input, CancellationToken cancellationToken = default)
    {
        var query = new ModerationQueueQuery(input.View, input.CityId, input.CategoryId,
            Clock.Now.AddDays(-_moderationOptions.RecentlyPublishedDays));
        var total = await _caseRepository.CountQueueAsync(query, cancellationToken);
        var entries = await _caseRepository.GetQueueAsync(query, input.SkipCount, input.MaxResultCount, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(entries.Select(e => e.Report.AreaId), cancellationToken);
        return new PagedResultDto<ModerationQueueItemDto>(total, entries.Select(e => new ModerationQueueItemDto
        {
            Id = e.Report.Id,
            Title = e.Report.Title,
            CategoryId = e.Report.CategoryId,
            SubCategoryId = e.Report.SubCategoryId,
            AreaPath = paths.GetValueOrDefault(e.Report.AreaId, ""),
            Visibility = e.Report.Visibility,
            ObservedAt = e.Report.ObservedAt,
            SubmittedAt = e.Report.SubmittedAt!.Value,
            AttachmentCount = e.Report.Attachments.Count,
            Reasons = e.Case.Reasons,
            FlagCount = e.Case.FlagCount,
            Decision = e.Case.Decision,
            ResolvedAt = e.Case.ResolvedAt
        }).ToList());
    }

    public virtual async Task<ModerationReportDto> GetReportAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await ToDtoAsync(await GetSubmittedAsync(id, cancellationToken), cancellationToken);
    }

    public virtual async Task<IRemoteStreamContent> GetAttachmentAsync(Guid id, Guid attachmentId, CancellationToken cancellationToken = default)
    {
        var file = await _attachmentManager.GetAsync(await GetSubmittedAsync(id, cancellationToken), attachmentId, cancellationToken);
        return new RemoteStreamContent(file.Content, null, file.ContentType);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> ApproveAsync(Guid id, ApproveReportDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.ApproveAsync(report, CurrentUser.GetId(), input.CategoryId, input.SubCategoryId, input.Note,
            input.SignalId, cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    public virtual async Task<ListResultDto<SignalCandidateDto>> GetSignalCandidatesAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        var current = await _signalRepository.FindActiveLinkAsync(report.Id, cancellationToken);
        var matches = await _signalMatcher.FindAsync(new MatchQuery(report.CategoryId, report.SubCategoryId, report.Location, report.Title), MaxCandidates + 1,
            cancellationToken);
        var others = matches.Where(m => m.Signal.Id != current?.SignalId).Take(MaxCandidates).ToList();
        var paths = await _areaRepository.GetDisplayPathsAsync(others.Select(c => c.Signal.AreaId), cancellationToken);
        return new ListResultDto<SignalCandidateDto>(others.Select(c =>
        {
            var dto = SignalDtoMapper.Fill(new SignalCandidateDto(), c.Signal, paths.GetValueOrDefault(c.Signal.AreaId, ""));
            dto.DistanceMeters = Math.Round(c.DistanceMeters);
            dto.DaysSinceLastSeen = (int)c.DaysSinceLastSeen;
            dto.TextSimilarity = Math.Round(c.TextSimilarity, 2);
            dto.Score = Math.Round(c.Score, 2);
            dto.IsSuggested = c == others[0] && c.Score >= _signalOptions.SuggestedMatchScore;
            return dto;
        }).ToList());
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> MoveReportAsync(Guid id, MoveReportDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.MoveAsync(report, CurrentUser.GetId(), input.SignalId, cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> UnpublishAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.UnpublishAsync(report, CurrentUser.GetId(), input.Reason, input.Note, cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> RejectAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.RejectAsync(report, CurrentUser.GetId(), input.Reason, input.Note, cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> ReviseAsync(Guid id, ReviseReportDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.ReviseAsync(report, CurrentUser.GetId(),
            new ModerationRevision(input.Publish, input.Reason, input.Note, input.SignalId), cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual Task LiftProbationAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return _moderationManager.LiftProbationAsync(userId, CurrentUser.GetId(), cancellationToken);
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<ModerationReportDto> RequestEditAsync(Guid id, ModerationDecisionDto input, CancellationToken cancellationToken = default)
    {
        var report = await GetSubmittedAsync(id, cancellationToken);
        await _moderationManager.RequestChangesAsync(report, CurrentUser.GetId(), input.Reason, input.Note ?? "", cancellationToken);
        return await SaveAndMapAsync(report, cancellationToken);
    }

    /// <summary>Moderators see reports that reached them; a draft never submitted stays its owner's.</summary>
    protected async Task<Report> GetSubmittedAsync(Guid id, CancellationToken cancellationToken)
    {
        var report = await _reportRepository.FindAsync(id, includeDetails: true, cancellationToken);
        return report is { SubmittedAt: not null }
            ? report
            : throw new EntityNotFoundException(typeof(Report), id);
    }

    /// <summary>The decision is saved first so the history returned includes it.</summary>
    private async Task<ModerationReportDto> SaveAndMapAsync(Report report, CancellationToken cancellationToken)
    {
        await CurrentUnitOfWork!.SaveChangesAsync(cancellationToken);
        return await ToDtoAsync(report, cancellationToken);
    }

    private async Task<ModerationReportDto> ToDtoAsync(Report report, CancellationToken cancellationToken)
    {
        var paths = await _areaRepository.GetDisplayPathsAsync([report.AreaId], cancellationToken);
        var cases = await _caseRepository.GetByReportAsync(report.Id, cancellationToken);
        var userNames = await GetUserNamesAsync(cases.Select(c => c.ResolvedBy).OfType<Guid>().Append(report.OwnerId), cancellationToken);

        var dto = ReportDtoMapper.Fill(new ModerationReportDto(), report, paths.GetValueOrDefault(report.AreaId, ""));
        dto.OwnerId = report.OwnerId;
        dto.OwnerUserName = userNames.GetValueOrDefault(report.OwnerId);
        dto.SignalId = (await _signalRepository.FindActiveLinkAsync(report.Id, cancellationToken))?.SignalId;
        dto.OwnerOnProbation = (await _standingRepository.FindAsync(report.OwnerId, cancellationToken: cancellationToken))?.OnProbation == true;
        dto.Reasons = cases.FirstOrDefault()?.Reasons ?? ScreeningFlag.None;
        dto.Decision = cases.FirstOrDefault(c => c.Decision is not null)?.Decision;
        dto.Cases = cases.Select(c => new ModerationCaseDto
        {
            Id = c.Id,
            Status = c.Status,
            Decision = c.Decision,
            Reason = c.Reason,
            Note = c.Note,
            CreationTime = c.CreationTime,
            ResolvedAt = c.ResolvedAt,
            ResolvedByUserName = c.ResolvedBy is { } by ? userNames.GetValueOrDefault(by) : null,
            Reasons = c.Reasons,
            FlagCount = c.FlagCount
        }).ToList();
        return dto;
    }

    private async Task<Dictionary<Guid, string>> GetUserNamesAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken)
    {
        var users = await _userRepository.GetListByIdsAsync(ids.Distinct(), cancellationToken: cancellationToken);
        return users.ToDictionary(u => u.Id, u => u.UserName);
    }
}
