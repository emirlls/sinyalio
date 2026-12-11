using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Me;
using Sinyalio.Dtos.Signals;
using Sinyalio.Permissions.Reports;
using Sinyalio.Permissions.Signals;
using Sinyalio.Services.Me;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Me;

[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/me")]
public class MyActivityController : SinyalioController, IMyActivityAppService
{
    private readonly IMyActivityAppService _activityAppService;

    public MyActivityController(IMyActivityAppService activityAppService)
    {
        _activityAppService = activityAppService;
    }

    [HttpGet("overview")]
    [Authorize(ReportPermissions.Default)]
    public Task<MyOverviewDto> GetOverviewAsync(CancellationToken cancellationToken = default)
        => _activityAppService.GetOverviewAsync(cancellationToken);

    [HttpGet("followed-signals")]
    [Authorize(SignalPermissions.Default)]
    public Task<PagedResultDto<SignalSummaryDto>> GetFollowedSignalsAsync([FromQuery] PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
        => _activityAppService.GetFollowedSignalsAsync(input, cancellationToken);

    [HttpGet("confirmed-signals")]
    [Authorize(SignalPermissions.Default)]
    public Task<PagedResultDto<SignalSummaryDto>> GetConfirmedSignalsAsync([FromQuery] PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
        => _activityAppService.GetConfirmedSignalsAsync(input, cancellationToken);
}
