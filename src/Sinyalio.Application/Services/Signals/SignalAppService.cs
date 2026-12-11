using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;
using Sinyalio.Dtos.Signals;
using Sinyalio.Entities.Signals;
using Sinyalio.Managers.Moderation;
using Sinyalio.Managers.Signals;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Permissions.Signals;
using Sinyalio.Repositories.Moderation;
using Volo.Abp.Users;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Services.Signals;

[AllowAnonymous]
public class SignalAppService : SinyalioAppService, ISignalAppService
{
    private const int StatsDays = 7;
    private const int TopCategoryCount = 3;

    private readonly ISignalRepository _signalRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly SignalOptions _options;
    private readonly IReportFlagRepository _flagRepository;
    private readonly ReportFlagManager _flagManager;

    public SignalAppService(ISignalRepository signalRepository, IAreaRepository areaRepository, IOptions<SignalOptions> options,
        IReportFlagRepository flagRepository, ReportFlagManager flagManager)
    {
        _flagRepository = flagRepository;
        _flagManager = flagManager;
        _signalRepository = signalRepository;
        _areaRepository = areaRepository;
        _options = options.Value;
    }

    public virtual async Task<PagedResultDto<SignalSummaryDto>> GetListAsync(SignalListInput input, CancellationToken cancellationToken = default)
    {
        var areaIds = input.AreaId is { } areaId
            ? await _areaRepository.GetSelfAndDescendantIdsAsync([areaId], cancellationToken)
            : null;
        var query = new SignalQuery(BoundsOf(input), input.CategoryId, input.Statuses, input.From, input.To, AreaIds: areaIds);
        var total = await _signalRepository.CountPublishedAsync(query, cancellationToken);
        var signals = await _signalRepository.GetPublishedListAsync(query, input.SkipCount,
            Math.Min(input.MaxResultCount, _options.MaxMapResults), cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(signals.Select(s => s.AreaId), cancellationToken);
        return new PagedResultDto<SignalSummaryDto>(total,
            signals.Select(s => SignalDtoMapper.Fill(new SignalSummaryDto(), s, paths.GetValueOrDefault(s.AreaId, ""))).ToList());
    }

    public virtual async Task<SignalDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var signal = await GetPublishedAsync(id, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync([signal.AreaId], cancellationToken);
        var dto = SignalDtoMapper.Fill(new SignalDto(), signal, paths.GetValueOrDefault(signal.AreaId, ""));
        dto.Summary = signal.Summary;
        dto.LastCalculatedAt = signal.LastCalculatedAt;
        return dto;
    }

    public virtual async Task<SignalAreaStatsDto> GetAreaStatsAsync(SignalAreaStatsInput input, CancellationToken cancellationToken = default)
    {
        var areaIds = input.AreaId is { } areaId
            ? await _areaRepository.GetSelfAndDescendantIdsAsync([areaId], cancellationToken)
            : null;
        var today = Clock.Now.ToUniversalTime().Date;
        var firstDay = today.AddDays(1 - StatsDays);
        var stats = await _signalRepository.GetPublishedStatsAsync(new SignalQuery(null, null, null, null, null, AreaIds: areaIds),
            Clock.Now.AddDays(-StatsDays), firstDay, TopCategoryCount, cancellationToken);
        return new SignalAreaStatsDto
        {
            Total = stats.Total,
            Open = stats.Open,
            Resolved = stats.Resolved,
            ResolvedVotes = stats.ResolvedVotes,
            ConfirmedThisWeek = stats.ConfirmedSince,
            NewPerDay = Enumerable.Range(0, StatsDays).Select(d => stats.FirstSeenPerDay.GetValueOrDefault(firstDay.AddDays(d))).ToArray(),
            TopCategories = stats.TopCategories.Select(c => new CategoryCountDto { CategoryId = c.CategoryId, Count = c.Count }).ToList()
        };
    }

    [Authorize(ModerationPermissions.Manage)]
    public virtual async Task<SignalDto> UpdateTextAsync(Guid id, UpdateSignalTextDto input, CancellationToken cancellationToken = default)
    {
        var signal = await GetPublishedAsync(id, cancellationToken);
        signal.Describe(input.Title, input.Summary);
        await _signalRepository.UpdateAsync(signal, autoSave: true, cancellationToken);
        return await GetAsync(id, cancellationToken);
    }

    public virtual async Task<PagedResultDto<PublicSignalReportDto>> GetReportsAsync(Guid id, PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        await GetPublishedAsync(id, cancellationToken);
        var total = await _signalRepository.CountPublicReportsAsync(id, cancellationToken);
        var reports = await _signalRepository.GetPublicReportsAsync(id, input.SkipCount, input.MaxResultCount, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(reports.Select(r => r.AreaId), cancellationToken);
        var me = CurrentUser.Id;
        var flagged = me is null
            ? []
            : await _flagRepository.GetFlaggedReportIdsAsync(me.Value, reports.Select(r => r.ReportId), cancellationToken);
        return new PagedResultDto<PublicSignalReportDto>(total, reports.Select(r => new PublicSignalReportDto
        {
            Id = r.ReportId,
            Title = r.Title,
            Description = r.Description,
            ObservedAt = r.ObservedAt,
            AreaPath = paths.GetValueOrDefault(r.AreaId, ""),
            IsMine = r.OwnerId == me,
            FlaggedByMe = flagged.Contains(r.ReportId)
        }).ToList());
    }

    [Authorize(SignalPermissions.Default)]
    public virtual async Task FlagReportAsync(Guid reportId, FlagReportDto input, CancellationToken cancellationToken = default)
    {
        await _flagManager.FlagAsync(reportId, CurrentUser.GetId(), input.Reason, input.Note, cancellationToken);
    }

    private async Task<Signal> GetPublishedAsync(Guid id, CancellationToken cancellationToken)
    {
        var signal = await _signalRepository.FindAsync(id, cancellationToken: cancellationToken);
        return signal is { IsPublished: true } ? signal : throw new EntityNotFoundException(typeof(Signal), id);
    }

    private static Envelope? BoundsOf(SignalListInput input) =>
        input is { MinLongitude: { } west, MaxLongitude: { } east, MinLatitude: { } south, MaxLatitude: { } north }
            ? new Envelope(west, east, south, north)
            : null;
}
