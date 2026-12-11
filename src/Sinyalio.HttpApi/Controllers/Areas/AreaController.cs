using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sinyalio.Dtos.Areas;
using Sinyalio.Services.Areas;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace Sinyalio.Controllers.Areas;

/// <summary>Public: visitors pick a city and browse the map before signing in.</summary>
[AllowAnonymous]
[RemoteService(Name = SinyalioRemoteServiceConsts.RemoteServiceName)]
[Area(SinyalioRemoteServiceConsts.ModuleName)]
[Route(SinyalioRemoteServiceConsts.RoutePrefix + "/areas")]
public class AreaController : SinyalioController, IAreaAppService
{
    private readonly IAreaAppService _areaAppService;

    public AreaController(IAreaAppService areaAppService)
    {
        _areaAppService = areaAppService;
    }

    [HttpGet("search")]
    public Task<ListResultDto<AreaDto>> SearchAsync([FromQuery] AreaSearchInput input, CancellationToken cancellationToken = default)
        => _areaAppService.SearchAsync(input, cancellationToken);

    [HttpGet]
    public Task<ListResultDto<AreaDto>> GetListAsync([FromQuery] AreaListInput input, CancellationToken cancellationToken = default)
        => _areaAppService.GetListAsync(input, cancellationToken);

    [HttpGet("resolve")]
    public Task<AreaResolutionDto> ResolveAsync([FromQuery] AreaResolveInput input, CancellationToken cancellationToken = default)
        => _areaAppService.ResolveAsync(input, cancellationToken);
}
