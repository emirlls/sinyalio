using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Platform;
using Sinyalio.Permissions.Platform;
using Sinyalio.Services.Platform;
using Volo.Abp;

namespace Sinyalio.Controllers.Platform;

[Authorize(PlatformPermissions.Dashboard)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/platform/dashboard")]
public class PlatformDashboardController : SinyalioController, IPlatformDashboardAppService
{
    private readonly IPlatformDashboardAppService _dashboardAppService;

    public PlatformDashboardController(IPlatformDashboardAppService dashboardAppService)
    {
        _dashboardAppService = dashboardAppService;
    }

    [HttpGet]
    public Task<PlatformDashboardDto> GetAsync([FromQuery] PlatformDashboardInput input, CancellationToken cancellationToken = default)
        => _dashboardAppService.GetAsync(input, cancellationToken);
}
