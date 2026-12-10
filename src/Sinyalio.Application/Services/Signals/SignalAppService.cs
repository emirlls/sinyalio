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
using Sinyalio.Managers.Signals;
using Sinyalio.Organizations;
using Sinyalio.Repositories.Areas;
using Sinyalio.Repositories.Signals;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Domain.Entities;

namespace Sinyalio.Services.Signals;

[AllowAnonymous]
public class SignalAppService : SinyalioAppService, ISignalAppService
{
    private readonly ISignalRepository _signalRepository;
    private readonly IAreaRepository _areaRepository;
    private readonly SignalOptions _options;
    private readonly InstitutionUpdateReader _institutionUpdates;

    public SignalAppService(ISignalRepository signalRepository, IAreaRepository areaRepository, IOptions<SignalOptions> options,
        InstitutionUpdateReader institutionUpdates)
    {
        _institutionUpdates = institutionUpdates;
        _signalRepository = signalRepository;
        _areaRepository = areaRepository;
        _options = options.Value;
    }

    public virtual async Task<PagedResultDto<SignalSummaryDto>> GetListAsync(SignalListInput input, CancellationToken cancellationToken = default)
    {
        var query = new SignalQuery(BoundsOf(input), input.CategoryId, input.Statuses, input.From, input.To);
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
        dto.InstitutionUpdates = await _institutionUpdates.GetAsync(signal.Id, cancellationToken);
        return dto;
    }

    public virtual async Task<PagedResultDto<PublicSignalReportDto>> GetReportsAsync(Guid id, PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
    {
        await GetPublishedAsync(id, cancellationToken);
        var total = await _signalRepository.CountPublicReportsAsync(id, cancellationToken);
        var reports = await _signalRepository.GetPublicReportsAsync(id, input.SkipCount, input.MaxResultCount, cancellationToken);
        var paths = await _areaRepository.GetDisplayPathsAsync(reports.Select(r => r.AreaId), cancellationToken);
        return new PagedResultDto<PublicSignalReportDto>(total, reports.Select(r => new PublicSignalReportDto
        {
            Id = r.ReportId,
            Title = r.Title,
            Description = r.Description,
            ObservedAt = r.ObservedAt,
            AreaPath = paths.GetValueOrDefault(r.AreaId, "")
        }).ToList());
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
