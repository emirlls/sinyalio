using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Platform;
using Sinyalio.Permissions.Platform;
using Sinyalio.Services.Platform;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Platform;

[Authorize(PlatformPermissions.Users)]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/platform/users")]
public class PlatformUserController : SinyalioController, IPlatformUserAppService
{
    private readonly IPlatformUserAppService _userAppService;

    public PlatformUserController(IPlatformUserAppService userAppService)
    {
        _userAppService = userAppService;
    }

    [HttpGet]
    public Task<PagedResultDto<PlatformUserDto>> GetListAsync([FromQuery] PlatformUserListInput input, CancellationToken cancellationToken = default)
        => _userAppService.GetListAsync(input, cancellationToken);

    [HttpGet("{id:guid}")]
    public Task<PlatformUserDto> GetAsync(Guid id, CancellationToken cancellationToken = default)
        => _userAppService.GetAsync(id, cancellationToken);

    [HttpGet("{id:guid}/reports")]
    public Task<PagedResultDto<PlatformUserReportDto>> GetReportsAsync(Guid id, [FromQuery] PagedResultRequestDto input,
        CancellationToken cancellationToken = default)
        => _userAppService.GetReportsAsync(id, input, cancellationToken);
}
