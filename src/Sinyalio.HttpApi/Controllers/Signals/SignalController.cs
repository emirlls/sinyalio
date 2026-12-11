using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Sinyalio.Dtos.Signals;
using Sinyalio.Permissions.Moderation;
using Sinyalio.Permissions.Signals;
using Sinyalio.RateLimiting;
using Sinyalio.Services.Signals;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Signals;

[AllowAnonymous]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/signals")]
public class SignalController : SinyalioController, ISignalAppService
{
    private readonly ISignalAppService _signalAppService;

    public SignalController(ISignalAppService signalAppService)
    {
        _signalAppService = signalAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<SignalSummaryDto>> GetListAsync([FromQuery] SignalListInput input, CancellationToken cancellationToken = default)
        => _signalAppService.GetListAsync(input, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<SignalDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _signalAppService.GetAsync(id, cancellationToken);

    [HttpGet("area-stats")]
    public Task<SignalAreaStatsDto> GetAreaStatsAsync([FromQuery] SignalAreaStatsInput input, CancellationToken cancellationToken = default)
        => _signalAppService.GetAreaStatsAsync(input, cancellationToken);

    [HttpPut("{id:guid}/text")]
    [Authorize(ModerationPermissions.Manage)]
    public Task<SignalDto> UpdateTextAsync(Guid id, UpdateSignalTextDto input, CancellationToken cancellationToken = default)
        => _signalAppService.UpdateTextAsync(id, input, cancellationToken);

    [HttpGet("{id:guid}/reports")]
    public Task<PagedResultDto<PublicSignalReportDto>> GetReportsAsync(Guid id, [FromQuery] PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
        => _signalAppService.GetReportsAsync(id, input, cancellationToken);

    [HttpPost("reports/{reportId:guid}/flag")]
    [EnableRateLimiting(RateLimitPolicies.ParticipationWrites)]
    [Authorize(SignalPermissions.Default)]
    public Task FlagReportAsync(Guid reportId, FlagReportDto input, CancellationToken cancellationToken = default)
        => _signalAppService.FlagReportAsync(reportId, input, cancellationToken);
}
