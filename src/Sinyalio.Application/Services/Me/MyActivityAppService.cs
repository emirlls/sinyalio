using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Sinyalio.Dtos.Me;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Reports;
using Sinyalio.Entities.Signals;
using Sinyalio.Enums;
using Sinyalio.Permissions.Reports;
using Sinyalio.Permissions.Signals;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Reports;
using Sinyalio.Repositories.Signals;
using Sinyalio.Services.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Users;

namespace Sinyalio.Services.Me;

public class MyActivityAppService : SinyalioAppService, IMyActivityAppService
{
    private readonly IReportRepository _reportRepository;
    private readonly ISignalRepository _signalRepository;
    private readonly IRepository<SignalFollow, Guid> _followRepository;
    private readonly IRepository<SignalConfirmation, Guid> _confirmationRepository;
    private readonly IAreaRepository _areaRepository;

    public MyActivityAppService(
        IReportRepository reportRepository,
        ISignalRepository signalRepository,
        IRepository<SignalFollow, Guid> followRepository,
        IRepository<SignalConfirmation, Guid> confirmationRepository,
        IAreaRepository areaRepository)
    {
        _reportRepository = reportRepository;
        _signalRepository = signalRepository;
        _followRepository = followRepository;
        _confirmationRepository = confirmationRepository;
        _areaRepository = areaRepository;
    }

    [Authorize(ReportPermissions.Default)]
    public virtual async Task<MyOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
    {
        var userId = CurrentUser.GetId();
        var reports = (await _reportRepository.GetQueryableAsync()).Where(r => r.OwnerId == userId);
        var byState = await AsyncExecuter.ToListAsync(
            reports.GroupBy(r => new { r.Status, r.ModerationStatus }).Select(g => new { g.Key.Status, g.Key.ModerationStatus, Count = g.Count() }),
            cancellationToken);
        int CountOf(Func<ReportStatus, ModerationStatus, bool> state) =>
            byState.Where(s => state(s.Status, s.ModerationStatus)).Sum(s => s.Count);

        return new MyOverviewDto
        {
            DraftCount = CountOf((status, _) => status == ReportStatus.Draft),
            InReviewCount = CountOf((status, moderation) => status == ReportStatus.Submitted && moderation == ModerationStatus.Pending),
            PublishedCount = CountOf((status, moderation) => status == ReportStatus.Submitted && moderation == ModerationStatus.Approved),
            FollowingCount = await AsyncExecuter.CountAsync(await FollowedPublishedAsync(userId), cancellationToken),
            ConfirmationCount = await AsyncExecuter.CountAsync(await ConfirmedPublishedAsync(userId), cancellationToken)
        };
    }

    [Authorize(SignalPermissions.Default)]
    public virtual async Task<PagedResultDto<SignalSummaryDto>> GetFollowedSignalsAsync(PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        return await PageAsync(await FollowedPublishedAsync(CurrentUser.GetId()), input, cancellationToken);
    }

    [Authorize(SignalPermissions.Default)]
    public virtual async Task<PagedResultDto<SignalSummaryDto>> GetConfirmedSignalsAsync(PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        return await PageAsync(await ConfirmedPublishedAsync(CurrentUser.GetId()), input, cancellationToken);
    }

    private async Task<PagedResultDto<SignalSummaryDto>> PageAsync(IQueryable<Signal> query, PagedResultRequestDto input,
        CancellationToken cancellationToken)
    {
        var total = await AsyncExecuter.CountAsync(query, cancellationToken);
        var signals = await AsyncExecuter.ToListAsync(
            query.OrderByDescending(s => s.LastObservedAt).Skip(input.SkipCount).Take(input.MaxResultCount), cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(signals.Select(s => s.AreaId), cancellationToken);
        return new PagedResultDto<SignalSummaryDto>(total,
            signals.Select(s => SignalDtoMapper.Fill(new SignalSummaryDto(), s, paths.GetValueOrDefault(s.AreaId, ""))).ToList());
    }

    private async Task<IQueryable<Signal>> ConfirmedPublishedAsync(Guid userId)
    {
        var confirmations = await _confirmationRepository.GetQueryableAsync();
        return (await _signalRepository.GetQueryableAsync())
            .Where(s => s.IsPublished && confirmations.Any(c => c.SignalId == s.Id && c.UserId == userId));
    }

    private async Task<IQueryable<Signal>> FollowedPublishedAsync(Guid userId)
    {
        var follows = await _followRepository.GetQueryableAsync();
        return (await _signalRepository.GetQueryableAsync())
            .Where(s => s.IsPublished && follows.Any(f => f.SignalId == s.Id && f.UserId == userId));
    }
}
